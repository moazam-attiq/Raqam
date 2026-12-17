using Raqam.Domain.Common;
using Raqam.Domain.Transactions;

namespace Raqam.Domain.Imports;

/// <summary>
/// What one statement line turned into. Valid rows carry every parsed field; an invalid row carries the first
/// problem in plain words and nothing else.
/// </summary>
public sealed record RowEvaluation(
    bool IsValid,
    string? Message,
    DateOnly? Date,
    decimal? Amount,
    TransactionType? Type,
    string? Description,
    string? Reference)
{
    public static RowEvaluation Invalid(string message) => new(false, message, null, null, null, null, null);
}

/// <summary>
/// Turns one raw row and a complete mapping into a transaction-shaped record or the first problem (D057, D059).
/// It applies the same date and amount limits the ledger does, so a valid row is one the ledger accepts
/// apart from the category, which the person chooses in the review.
/// </summary>
public static class ImportRowEvaluator
{
    public const int ReferenceMaxLength = 200;

    private static readonly DateOnly EarliestDate = new(2000, 1, 1);

    /// <param name="latestAllowedDate">The last date a transaction may have: UTC today plus one day (D051).</param>
    public static RowEvaluation Evaluate(IReadOnlyList<string> cells, ImportMapping mapping, DateOnly latestAllowedDate)
    {
        ArgumentNullException.ThrowIfNull(cells);
        ArgumentNullException.ThrowIfNull(mapping);

        var dateText = Cell(cells, mapping.DateColumn);

        if (dateText.Length == 0)
            return RowEvaluation.Invalid("The date is missing.");

        var format = mapping.DateFormat!;

        if (!DateFormats.TryParse(dateText, format, out var date))
            return RowEvaluation.Invalid($"The date \"{Short(dateText)}\" does not match {DateFormats.Label(format)}.");

        if (date < EarliestDate)
            return RowEvaluation.Invalid("The date is before 2000.");

        if (date > latestAllowedDate)
            return RowEvaluation.Invalid("The date is in the future.");

        var amount = ReadAmount(cells, mapping, out var type, out var problem);

        if (problem is not null)
            return RowEvaluation.Invalid(problem);

        var description = Collapse(Cell(cells, mapping.DescriptionColumn));

        if (description.Length == 0)
            return RowEvaluation.Invalid("The description is missing.");

        if (description.Length > Transaction.DescriptionMaxLength)
            return RowEvaluation.Invalid($"The description is longer than {Transaction.DescriptionMaxLength} characters.");

        var reference = Collapse(Cell(cells, mapping.ReferenceColumn));

        if (reference.Length > ReferenceMaxLength)
            reference = reference[..ReferenceMaxLength];

        return new RowEvaluation(true, null, date, amount, type, description, reference.Length == 0 ? null : reference);
    }

    private static decimal ReadAmount(
        IReadOnlyList<string> cells, ImportMapping mapping, out TransactionType type, out string? problem)
    {
        type = TransactionType.Expense;
        problem = null;

        if (mapping.AmountLayout == AmountLayout.Signed)
        {
            var text = Cell(cells, mapping.AmountColumn);
            var status = AmountParser.Parse(text, mapping.DecimalSeparator, out var value);

            problem = Describe(status, "amount", text);

            if (problem is not null)
                return 0m;

            if (value == 0m)
            {
                problem = "The amount cannot be zero.";
                return 0m;
            }

            var isExpense = value < 0m;

            if (mapping.InvertSign)
                isExpense = !isExpense;

            type = isExpense ? TransactionType.Expense : TransactionType.Income;
            return Math.Abs(value);
        }

        var debitText = Cell(cells, mapping.DebitColumn);
        var creditText = Cell(cells, mapping.CreditColumn);
        var debitStatus = AmountParser.Parse(debitText, mapping.DecimalSeparator, out var debit);
        var creditStatus = AmountParser.Parse(creditText, mapping.DecimalSeparator, out var credit);

        problem = Describe(debitStatus, "debit amount", debitText) ?? Describe(creditStatus, "credit amount", creditText);

        if (problem is not null)
            return 0m;

        if (debit < 0m || credit < 0m)
        {
            problem = "Debit and credit amounts should not be negative.";
            return 0m;
        }

        // A bank often writes 0.00 in the column that does not apply, so zero counts as empty here.
        var hasDebit = debitStatus == AmountParseStatus.Ok && debit > 0m;
        var hasCredit = creditStatus == AmountParseStatus.Ok && credit > 0m;

        if (hasDebit && hasCredit)
        {
            problem = "Both the debit and the credit column have an amount.";
            return 0m;
        }

        if (!hasDebit && !hasCredit)
        {
            problem = debitStatus == AmountParseStatus.Ok || creditStatus == AmountParseStatus.Ok
                ? "The amount cannot be zero."
                : "The amount is missing.";
            return 0m;
        }

        type = hasDebit ? TransactionType.Expense : TransactionType.Income;
        return hasDebit ? debit : credit;
    }

    /// <summary>The problem for a parse result, or null when it is fine or simply empty (the caller decides what empty means).</summary>
    private static string? Describe(AmountParseStatus status, string field, string text) => status switch
    {
        AmountParseStatus.Ok => null,
        AmountParseStatus.Empty when field == "amount" => "The amount is missing.",
        AmountParseStatus.Empty => null,
        AmountParseStatus.Invalid => $"The {field} \"{Short(text)}\" is not a number.",
        AmountParseStatus.TooManyDecimals => $"The {field} has more than 2 decimal places.",
        AmountParseStatus.TooLarge => $"The {field} is too large.",
        _ => $"The {field} could not be read.",
    };

    private static string Cell(IReadOnlyList<string> cells, int? index) =>
        index is { } i && i >= 0 && i < cells.Count ? cells[i].Trim() : string.Empty;

    private static string Short(string text) => text.Length <= 40 ? text : text[..40] + "…";

    /// <summary>Trims and turns every run of whitespace into one space; banks pad descriptions with spaces.</summary>
    internal static string Collapse(string text) =>
        string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
