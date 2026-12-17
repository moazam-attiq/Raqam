using Raqam.Domain.Categories;
using Raqam.Domain.Common;
using Raqam.Domain.Imports;
using Raqam.Domain.Transactions;
using Xunit;

namespace Raqam.Domain.Tests;

public class ImportRowTests
{
    private readonly Guid _userId = TestData.NewUserId();
    private readonly Guid _batchId = Guid.NewGuid();
    private readonly Guid _accountId = Guid.NewGuid();

    private ImportRow NewRow(int number = 7) =>
        ImportRow.Create(_userId, _batchId, number, ["05/11/2026", "Coffee", "-450.50"]);

    private static RowEvaluation Expense(string description = "Coffee") =>
        new(true, null, new DateOnly(2026, 11, 5), 450.50m, TransactionType.Expense, description, null);

    private static RowEvaluation Income() =>
        new(true, null, new DateOnly(2026, 11, 5), 1000m, TransactionType.Income, "Salary", "REF");

    private ImportRow Valid()
    {
        var row = NewRow();
        row.ApplyEvaluation(Expense(), _accountId);
        return row;
    }

    private Category ExpenseCategory() => TestData.NewCategory(_userId, CategoryType.Expense, "Food");

    private Category IncomeCategory() => TestData.NewCategory(_userId, CategoryType.Income, "Salary");

    [Fact]
    public void A_new_row_keeps_its_cells_and_waits_for_a_mapping()
    {
        var row = NewRow();

        Assert.Equal(7, row.RowNumber);
        Assert.Equal(["05/11/2026", "Coffee", "-450.50"], row.RawCells);
        Assert.Equal(ImportRowStatus.Pending, row.Status);
        Assert.False(row.Included);
        Assert.False(row.IsImportable);
    }

    [Fact]
    public void Create_refuses_a_bad_row_number()
    {
        Assert.Throws<DomainException>(() => ImportRow.Create(_userId, _batchId, 0, ["a"]));
    }

    [Fact]
    public void A_valid_evaluation_fills_the_row_and_includes_it()
    {
        var row = Valid();

        Assert.Equal(ImportRowStatus.Valid, row.Status);
        Assert.True(row.Included);
        Assert.Equal(new DateOnly(2026, 11, 5), row.ParsedDate);
        Assert.Equal(450.50m, row.ParsedAmount);
        Assert.Equal(TransactionType.Expense, row.ParsedType);
        Assert.Equal("Coffee", row.ParsedDescription);
        Assert.Equal(64, row.DuplicateFingerprint!.Length);
        Assert.Null(row.CategoryId);
    }

    [Fact]
    public void An_invalid_evaluation_keeps_only_the_message_and_cannot_be_included()
    {
        var row = NewRow();
        row.ApplyEvaluation(RowEvaluation.Invalid("The date is missing."), _accountId);

        Assert.Equal(ImportRowStatus.Invalid, row.Status);
        Assert.Equal("The date is missing.", row.Message);
        Assert.False(row.Included);
        Assert.Null(row.ParsedAmount);
        Assert.Null(row.DuplicateFingerprint);
        Assert.Throws<DomainException>(() => row.SetIncluded(true));
    }

    [Fact]
    public void A_possible_duplicate_is_left_out_but_the_person_can_include_it()
    {
        var row = Valid();
        row.MarkPossibleDuplicate("Looks like a transaction already recorded on 5 Nov.");

        Assert.Equal(ImportRowStatus.PossibleDuplicate, row.Status);
        Assert.False(row.Included);
        Assert.True(row.IsImportable);

        row.SetIncluded(true);

        Assert.True(row.Included);
    }

    [Fact]
    public void Only_a_valid_row_can_be_marked_a_duplicate()
    {
        var row = NewRow();

        Assert.Throws<DomainException>(() => row.MarkPossibleDuplicate("x"));
    }

    [Fact]
    public void A_row_can_be_excluded_and_included_again()
    {
        var row = Valid();

        row.SetIncluded(false);
        Assert.False(row.Included);

        row.SetIncluded(true);
        Assert.True(row.Included);
    }

    [Fact]
    public void An_expense_row_takes_an_expense_category()
    {
        var row = Valid();
        var category = ExpenseCategory();

        row.SetCategory(category);

        Assert.Equal(category.Id, row.CategoryId);
    }

    [Fact]
    public void An_income_row_takes_an_income_category()
    {
        var row = NewRow();
        row.ApplyEvaluation(Income(), _accountId);
        var category = IncomeCategory();

        row.SetCategory(category);

        Assert.Equal(category.Id, row.CategoryId);
    }

    [Fact]
    public void A_category_of_the_wrong_type_is_refused()
    {
        var expenseRow = Valid();
        var incomeRow = NewRow();
        incomeRow.ApplyEvaluation(Income(), _accountId);

        Assert.Throws<DomainException>(() => expenseRow.SetCategory(IncomeCategory()));
        Assert.Throws<DomainException>(() => incomeRow.SetCategory(ExpenseCategory()));
    }

    [Fact]
    public void Another_owners_or_an_archived_category_is_refused()
    {
        var row = Valid();
        var foreign = TestData.NewCategory(TestData.NewUserId(), CategoryType.Expense);
        var archived = ExpenseCategory();
        archived.Archive(TestData.Later);

        Assert.Throws<DomainException>(() => row.SetCategory(foreign));
        Assert.Throws<DomainException>(() => row.SetCategory(archived));
    }

    [Fact]
    public void An_invalid_row_cannot_have_a_category()
    {
        var row = NewRow();
        row.ApplyEvaluation(RowEvaluation.Invalid("bad"), _accountId);

        Assert.Throws<DomainException>(() => row.SetCategory(ExpenseCategory()));
    }

    [Fact]
    public void A_category_can_be_cleared()
    {
        var row = Valid();
        row.SetCategory(ExpenseCategory());

        row.ClearCategory();

        Assert.Null(row.CategoryId);
    }

    [Fact]
    public void Evaluating_again_resets_the_persons_choices()
    {
        var row = Valid();
        row.SetCategory(ExpenseCategory());
        row.SetIncluded(false);

        row.ApplyEvaluation(Expense("Tea"), _accountId);

        Assert.Null(row.CategoryId);
        Assert.True(row.Included);
        Assert.Equal("Tea", row.ParsedDescription);
    }

    [Fact]
    public void Skipping_clears_everything_parsed()
    {
        var row = Valid();

        row.Skip();

        Assert.Equal(ImportRowStatus.Skipped, row.Status);
        Assert.Null(row.ParsedDate);
        Assert.False(row.Included);
        Assert.False(row.IsImportable);
    }

    [Fact]
    public void An_imported_row_no_longer_changes()
    {
        var row = Valid();
        var transactionId = Guid.NewGuid();

        row.MarkImported(transactionId);

        Assert.Equal(transactionId, row.CreatedTransactionId);
        Assert.Throws<DomainException>(() => row.SetIncluded(false));
        Assert.Throws<DomainException>(() => row.ClearCategory());
        Assert.Throws<DomainException>(() => row.SetCategory(ExpenseCategory()));
        Assert.Throws<DomainException>(() => row.ApplyEvaluation(Expense(), _accountId));
        Assert.Throws<DomainException>(() => row.Skip());
        Assert.Throws<DomainException>(() => row.MarkImported(Guid.NewGuid()));
    }

    [Fact]
    public void Only_an_approved_row_can_be_marked_imported()
    {
        var excluded = Valid();
        excluded.SetIncluded(false);

        var invalid = NewRow();
        invalid.ApplyEvaluation(RowEvaluation.Invalid("bad"), _accountId);

        Assert.Throws<DomainException>(() => excluded.MarkImported(Guid.NewGuid()));
        Assert.Throws<DomainException>(() => invalid.MarkImported(Guid.NewGuid()));
        Assert.Throws<DomainException>(() => NewRow().MarkImported(Guid.NewGuid()));
    }

    [Fact]
    public void A_long_message_is_cut_to_the_column_size()
    {
        var row = NewRow();
        row.ApplyEvaluation(RowEvaluation.Invalid(new string('x', ImportRow.MessageMaxLength + 100)), _accountId);

        Assert.Equal(ImportRow.MessageMaxLength, row.Message!.Length);
    }
}
