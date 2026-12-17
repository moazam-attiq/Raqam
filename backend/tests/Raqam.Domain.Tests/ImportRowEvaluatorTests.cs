using Raqam.Domain.Imports;
using Raqam.Domain.Transactions;
using Xunit;

namespace Raqam.Domain.Tests;

public class ImportRowEvaluatorTests
{
    private static readonly DateOnly LatestAllowed = new(2026, 11, 24);

    // Date, description, amount.
    private static readonly ImportMapping Signed =
        new(1, 0, "d/M/yyyy", 1, null, AmountLayout.Signed, 2, null, null, false, '.');

    // Date, description, debit, credit, reference.
    private static readonly ImportMapping DebitCredit =
        new(1, 0, "d/M/yyyy", 1, 4, AmountLayout.DebitCredit, null, 2, 3, false, '.');

    private static RowEvaluation Run(ImportMapping mapping, params string[] cells) =>
        ImportRowEvaluator.Evaluate(cells, mapping, LatestAllowed);

    [Fact]
    public void A_negative_signed_amount_is_an_expense()
    {
        var result = Run(Signed, "05/11/2026", "Coffee", "-450.50");

        Assert.True(result.IsValid);
        Assert.Equal(new DateOnly(2026, 11, 5), result.Date);
        Assert.Equal(TransactionType.Expense, result.Type);
        Assert.Equal(TestData.Amount("450.50"), result.Amount);
        Assert.Equal("Coffee", result.Description);
    }

    [Fact]
    public void A_positive_signed_amount_is_income()
    {
        var result = Run(Signed, "05/11/2026", "Salary", "Rs 150,000.00");

        Assert.True(result.IsValid);
        Assert.Equal(TransactionType.Income, result.Type);
        Assert.Equal(TestData.Amount("150000"), result.Amount);
    }

    [Fact]
    public void Inverting_the_sign_swaps_the_direction()
    {
        var inverted = Signed with { InvertSign = true };

        Assert.Equal(TransactionType.Income, Run(inverted, "05/11/2026", "Refund", "-100").Type);
        Assert.Equal(TransactionType.Expense, Run(inverted, "05/11/2026", "Purchase", "100").Type);
    }

    [Fact]
    public void A_comma_decimal_mark_is_read_when_chosen()
    {
        var result = Run(Signed with { DecimalSeparator = ',' }, "05/11/2026", "Coffee", "-1.234,50");

        Assert.Equal(TestData.Amount("1234.50"), result.Amount);
    }

    [Fact]
    public void A_debit_is_an_expense_and_a_credit_is_income()
    {
        var expense = Run(DebitCredit, "05/11/2026", "Rent", "25,000.00", "", "REF1");
        var income = Run(DebitCredit, "06/11/2026", "Salary", "", "150,000.00", "REF2");

        Assert.Equal(TransactionType.Expense, expense.Type);
        Assert.Equal(TestData.Amount("25000"), expense.Amount);
        Assert.Equal("REF1", expense.Reference);
        Assert.Equal(TransactionType.Income, income.Type);
        Assert.Equal(TestData.Amount("150000"), income.Amount);
    }

    [Fact]
    public void A_zero_in_the_column_that_does_not_apply_is_fine()
    {
        var result = Run(DebitCredit, "05/11/2026", "Rent", "25000.00", "0.00", "");

        Assert.True(result.IsValid);
        Assert.Equal(TransactionType.Expense, result.Type);
        Assert.Null(result.Reference);
    }

    [Theory]
    [InlineData("100", "200", "Both the debit and the credit column have an amount.")]
    [InlineData("", "", "The amount is missing.")]
    [InlineData("0", "0.00", "The amount cannot be zero.")]
    [InlineData("-5", "", "Debit and credit amounts should not be negative.")]
    [InlineData("abc", "", "The debit amount \"abc\" is not a number.")]
    [InlineData("", "1.234", "The credit amount has more than 2 decimal places.")]
    public void Debit_and_credit_problems_are_explained(string debit, string credit, string message)
    {
        var result = Run(DebitCredit, "05/11/2026", "Something", debit, credit, "");

        Assert.False(result.IsValid);
        Assert.Equal(message, result.Message);
    }

    [Theory]
    [InlineData("", "The date is missing.")]
    [InlineData("2026-11-05", "The date \"2026-11-05\" does not match Day/month/year, 31/12/2026.")]
    [InlineData("31/02/2026", "The date \"31/02/2026\" does not match Day/month/year, 31/12/2026.")]
    [InlineData("25/11/2026", "The date is in the future.")]
    [InlineData("31/12/1999", "The date is before 2000.")]
    public void Date_problems_are_explained(string date, string message)
    {
        var result = Run(Signed, date, "Coffee", "-100");

        Assert.False(result.IsValid);
        Assert.Equal(message, result.Message);
    }

    [Fact]
    public void Tomorrow_is_the_last_allowed_date()
    {
        Assert.True(Run(Signed, "24/11/2026", "Coffee", "-100").IsValid);
    }

    [Theory]
    [InlineData("", "The amount is missing.")]
    [InlineData("abc", "The amount \"abc\" is not a number.")]
    [InlineData("500 Dr", "The amount \"500 Dr\" is not a number.")]
    [InlineData("10.001", "The amount has more than 2 decimal places.")]
    [InlineData("0", "The amount cannot be zero.")]
    [InlineData("99999999999999999999", "The amount is too large.")]
    public void Amount_problems_are_explained(string amount, string message)
    {
        var result = Run(Signed, "05/11/2026", "Coffee", amount);

        Assert.False(result.IsValid);
        Assert.Equal(message, result.Message);
    }

    [Fact]
    public void Only_the_first_problem_is_reported_in_date_amount_description_order()
    {
        var result = Run(Signed, "bad", "", "bad");

        Assert.Contains("date", result.Message);
    }

    [Fact]
    public void A_missing_description_is_invalid()
    {
        var result = Run(Signed, "05/11/2026", "   ", "-100");

        Assert.False(result.IsValid);
        Assert.Equal("The description is missing.", result.Message);
    }

    [Fact]
    public void A_description_that_is_too_long_is_invalid()
    {
        var result = Run(Signed, "05/11/2026", new string('x', Transaction.DescriptionMaxLength + 1), "-100");

        Assert.False(result.IsValid);
        Assert.Contains("500", result.Message);
    }

    [Fact]
    public void Descriptions_are_trimmed_and_their_spaces_collapsed()
    {
        var result = Run(Signed, "05/11/2026", "  COFFEE    SHOP   DHA ", "-100");

        Assert.Equal("COFFEE SHOP DHA", result.Description);
    }

    [Fact]
    public void A_long_reference_is_cut_not_refused()
    {
        var result = Run(DebitCredit, "05/11/2026", "Rent", "100", "", new string('r', ImportRowEvaluator.ReferenceMaxLength + 50));

        Assert.True(result.IsValid);
        Assert.Equal(ImportRowEvaluator.ReferenceMaxLength, result.Reference!.Length);
    }

    [Fact]
    public void A_row_shorter_than_the_header_reads_missing_cells_as_empty()
    {
        var result = Run(Signed, "05/11/2026", "Coffee");

        Assert.False(result.IsValid);
        Assert.Equal("The amount is missing.", result.Message);
    }

    [Fact]
    public void Text_that_looks_like_a_formula_stays_text()
    {
        var result = Run(Signed, "05/11/2026", "=HYPERLINK(\"x\")", "-100");

        Assert.True(result.IsValid);
        Assert.Equal("=HYPERLINK(\"x\")", result.Description);
    }
}
