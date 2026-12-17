using Raqam.Domain.Accounts;
using Raqam.Domain.Categories;
using Raqam.Domain.Common;
using Raqam.Domain.Debts;
using Raqam.Domain.RecurringTransactions;
using Raqam.Domain.Transactions;
using Xunit;

namespace Raqam.Domain.Tests;

public class DebtTests
{
    private readonly Guid _userId = TestData.NewUserId();

    private Account NewAccount(string name = "Cash") => TestData.NewAccount(_userId, name, 5000m);

    private (Debt Debt, Transaction Movement) Create(
        DebtDirection direction = DebtDirection.Lent, decimal amount = 1000m,
        Account? account = null, DateOnly? date = null, DateOnly? due = null) =>
        Debt.Create(_userId, Guid.NewGuid(), direction, "  Ali  ", amount, date ?? TestData.Today,
            account ?? NewAccount(), due, "  Principal  ", TestData.Now);

    [Fact]
    public void Creation_identity_stays_stable_after_metadata_changes()
    {
        var account = NewAccount();
        var due = TestData.Today.AddDays(2);
        var (debt, _) = Create(account: account, due: due);
        debt.UpdateDetails("New person", null, "New notes", TestData.Now);
        Assert.True(debt.MatchesCreation(DebtDirection.Lent, " Ali ", 1000m, TestData.Today, account.Id, due, " Principal "));
        Assert.False(debt.MatchesCreation(DebtDirection.Lent, "New person", 1000m, TestData.Today, account.Id, null, "New notes"));
        Assert.False(debt.MatchesCreation(DebtDirection.Lent, "Ali", 999m, TestData.Today, account.Id, due, "Principal"));
    }

    [Theory]
    [InlineData(DebtDirection.Lent, TransactionType.DebtLent, -1)]
    [InlineData(DebtDirection.Borrowed, TransactionType.DebtBorrowed, 1)]
    public void Origination_creates_one_category_free_movement_in_the_correct_cash_direction(
        DebtDirection direction, TransactionType expectedType, int sign)
    {
        var cash = NewAccount();
        var request = Guid.NewGuid();
        var (debt, movement) = Debt.Create(_userId, request, direction, "  Ali  ", 1000.25m, TestData.Today,
            cash, TestData.Today.AddDays(2), "  Principal  ", TestData.Now);

        Assert.NotEqual(Guid.Empty, debt.Id);
        Assert.Equal(_userId, debt.UserId);
        Assert.Equal(request, debt.RequestId);
        Assert.Equal(direction, debt.Direction);
        Assert.Equal(cash.Id, debt.AccountId);
        Assert.Equal("Ali", debt.PersonName);
        Assert.Equal("Principal", debt.Notes);
        Assert.Equal(1000.25m, debt.OriginalAmount);
        Assert.Equal(1000.25m, debt.OutstandingAmount);
        Assert.Equal(0m, debt.RepaidAmount);
        Assert.Equal(DebtStatus.Outstanding, debt.Status);
        Assert.Empty(debt.Repayments);

        Assert.Equal(debt.Id, movement.DebtId);
        Assert.Equal(_userId, movement.UserId);
        Assert.Null(movement.DebtRepaymentId);
        Assert.Null(movement.CategoryId);
        Assert.Null(movement.DestinationAccountId);
        Assert.Null(movement.ImportBatchId);
        Assert.Null(movement.RecurringTransactionId);
        Assert.Equal(cash.Id, movement.SourceAccountId);
        Assert.Equal(expectedType, movement.Type);
        Assert.Equal(debt.OriginalAmount, movement.Amount);
        Assert.Equal(debt.TransactionDate, movement.TransactionDate);
        Assert.Equal(sign * 1000.25m, movement.SignedEffectOn(cash.Id));
        Assert.Equal(0m, movement.SignedEffectOn(Guid.NewGuid()));
        // Domain creates ledger facts, never mutates the account's opening balance.
        Assert.Equal(5000m, cash.OpeningBalance);
    }

    [Theory]
    [InlineData(DebtDirection.Lent, TransactionType.DebtRepaymentReceived, 1)]
    [InlineData(DebtDirection.Borrowed, TransactionType.DebtRepaymentPaid, -1)]
    public void Repayment_on_a_different_account_posts_the_opposite_cash_direction(
        DebtDirection direction, TransactionType expectedType, int sign)
    {
        var cash = NewAccount();
        var bank = NewAccount("Bank");
        var (debt, _) = Create(direction, account: cash);
        var request = Guid.NewGuid();
        var (repayment, movement) = debt.RecordRepayment(request, 125.25m, TestData.Today, bank, "  Partial  ", TestData.Now);

        Assert.Equal(debt.Id, repayment.DebtId);
        Assert.Equal(_userId, repayment.UserId);
        Assert.Equal(request, repayment.RequestId);
        Assert.Equal(bank.Id, repayment.AccountId);
        Assert.Equal("Partial", repayment.Notes);
        Assert.Equal(125.25m, debt.RepaidAmount);
        Assert.Equal(874.75m, debt.OutstandingAmount);
        Assert.Equal(DebtStatus.Outstanding, debt.Status);
        Assert.Equal(debt.Id, movement.DebtId);
        Assert.Equal(repayment.Id, movement.DebtRepaymentId);
        Assert.Equal(_userId, movement.UserId);
        Assert.Equal(repayment.RepaymentDate, movement.TransactionDate);
        Assert.Equal(repayment.Amount, movement.Amount);
        Assert.Equal(expectedType, movement.Type);
        Assert.Equal(bank.Id, movement.SourceAccountId);
        Assert.Null(movement.CategoryId);
        Assert.Null(movement.DestinationAccountId);
        Assert.Equal(sign * 125.25m, movement.SignedEffectOn(bank.Id));
        Assert.Equal(0m, movement.SignedEffectOn(cash.Id));
        Assert.Equal(1, debt.Revision);
    }

    [Fact]
    public void Partial_and_exact_full_repayment_settle_and_clear_due_flags()
    {
        var account = NewAccount();
        var (debt, principal) = Create(DebtDirection.Lent, 100.03m, account, due: TestData.Today);
        Assert.True(debt.IsDueToday(TestData.Today));
        Assert.False(debt.IsOverdue(TestData.Today));
        Assert.True(debt.IsOverdue(TestData.Today.AddDays(1)));
        var (_, part) = debt.RecordRepayment(Guid.NewGuid(), 40.01m, TestData.Today, account, null, TestData.Now);
        var (_, final) = debt.RecordRepayment(Guid.NewGuid(), 60.02m, TestData.Today, account, null, TestData.Now);

        Assert.Equal(100.03m, debt.RepaidAmount);
        Assert.Equal(0m, debt.OutstandingAmount);
        Assert.Equal(DebtStatus.Settled, debt.Status);
        Assert.False(debt.IsDueToday(TestData.Today));
        Assert.False(debt.IsOverdue(TestData.Today.AddDays(1)));
        Assert.Equal(2, debt.Revision);
        Assert.Equal(2, debt.Repayments.Count);
        Assert.Equal(0m, principal.SignedEffectOn(account.Id) + part.SignedEffectOn(account.Id) + final.SignedEffectOn(account.Id));
        Assert.Throws<DomainException>(() => debt.RecordRepayment(Guid.NewGuid(), 0.01m, TestData.Today, account, null, TestData.Later));
    }

    [Fact]
    public void No_due_date_never_appears_overdue_or_due_today()
    {
        var (debt, _) = Create();
        Assert.False(debt.IsDueToday(TestData.Today));
        Assert.False(debt.IsOverdue(TestData.Today.AddYears(10)));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("1.001")]
    [InlineData("1000.01")]
    public void Invalid_or_excess_repayment_leaves_debt_and_history_unchanged(string text)
    {
        var (debt, _) = Create();
        Assert.Throws<DomainException>(() => debt.RecordRepayment(Guid.NewGuid(), TestData.Amount(text), TestData.Today, NewAccount(), null, TestData.Later));
        Assert.Equal(1000m, debt.OutstandingAmount);
        Assert.Empty(debt.Repayments);
        Assert.Equal(0, debt.Revision);
        Assert.Equal(TestData.Now, debt.UpdatedAtUtc);
    }

    [Fact]
    public void Cannot_repay_more_than_the_remaining_amount_after_partial_posting()
    {
        var (debt, _) = Create();
        var account = NewAccount();
        debt.RecordRepayment(Guid.NewGuid(), 999.99m, TestData.Today, account, null, TestData.Now);
        Assert.Throws<DomainException>(() => debt.RecordRepayment(Guid.NewGuid(), 0.02m, TestData.Today, account, null, TestData.Now));
        Assert.Single(debt.Repayments);
        Assert.Equal(0.01m, debt.OutstandingAmount);
    }

    [Fact]
    public void Duplicate_request_cannot_append_a_second_repayment()
    {
        var (debt, _) = Create();
        var guid = Guid.NewGuid();
        var account = NewAccount();
        debt.RecordRepayment(guid, 100m, TestData.Today, account, null, TestData.Now);
        Assert.Throws<DomainException>(() => debt.RecordRepayment(guid, 100m, TestData.Today, account, null, TestData.Later));
        Assert.Throws<DomainException>(() => debt.RecordRepayment(guid, 50m, TestData.Today, account, null, TestData.Later));
        Assert.Single(debt.Repayments);
        Assert.Equal(900m, debt.OutstandingAmount);
        Assert.Equal(1, debt.Revision);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("0.001")]
    [InlineData("10000000000000000")]
    public void Principal_must_be_positive_and_fit_the_money_precision(string text)
    {
        Assert.Throws<DomainException>(() => Create(amount: TestData.Amount(text)));
    }

    [Fact]
    public void Origination_refuses_foreign_and_archived_accounts_and_invalid_request()
    {
        var foreign = TestData.NewAccount(TestData.NewUserId());
        var archived = NewAccount();
        archived.Archive(TestData.Now);
        Assert.Throws<DomainException>(() => Create(account: foreign));
        Assert.Throws<DomainException>(() => Create(account: archived));
        Assert.Throws<DomainException>(() => Debt.Create(Guid.Empty, Guid.NewGuid(), DebtDirection.Lent, "Ali", 1m, TestData.Today, NewAccount(), null, null, TestData.Now));
        Assert.Throws<DomainException>(() => Debt.Create(_userId, Guid.Empty, DebtDirection.Lent, "Ali", 1m, TestData.Today, NewAccount(), null, null, TestData.Now));
        Assert.Throws<DomainException>(() => Create((DebtDirection)999));
    }

    [Fact]
    public void Invalid_debt_metadata_and_dates_are_rejected()
    {
        Assert.Throws<DomainException>(() => Create(date: DateOnly.MinValue));
        Assert.Throws<DomainException>(() => Create(date: TestData.Today.AddDays(2)));
        Assert.Throws<DomainException>(() => Create(due: TestData.Today.AddDays(-1)));
        Assert.Throws<DomainException>(() => Debt.Create(_userId, Guid.NewGuid(), DebtDirection.Borrowed, "  ", 1m, TestData.Today, NewAccount(), null, null, TestData.Now));
        Assert.Throws<DomainException>(() => Debt.Create(_userId, Guid.NewGuid(), DebtDirection.Borrowed, "Ali", 1m, TestData.Today, NewAccount(), null, new string('x', 501), TestData.Now));
    }

    [Fact]
    public void Repayment_refuses_foreign_archived_accounts_invalid_request_and_dates()
    {
        var (debt, _) = Create();
        var account = NewAccount();
        var archived = NewAccount();
        archived.Archive(TestData.Now);
        Assert.Throws<DomainException>(() => debt.RecordRepayment(Guid.NewGuid(), 1m, TestData.Today, TestData.NewAccount(TestData.NewUserId()), null, TestData.Now));
        Assert.Throws<DomainException>(() => debt.RecordRepayment(Guid.NewGuid(), 1m, TestData.Today, archived, null, TestData.Now));
        Assert.Throws<DomainException>(() => debt.RecordRepayment(Guid.Empty, 1m, TestData.Today, account, null, TestData.Now));
        Assert.Throws<DomainException>(() => debt.RecordRepayment(Guid.NewGuid(), 1m, TestData.Today.AddDays(-1), account, null, TestData.Now));
        Assert.Throws<DomainException>(() => debt.RecordRepayment(Guid.NewGuid(), 1m, TestData.Today.AddDays(2), account, null, TestData.Now));
        Assert.Throws<DomainException>(() => debt.RecordRepayment(Guid.NewGuid(), 1m, DateOnly.MinValue, account, null, TestData.Now));
        Assert.Empty(debt.Repayments);
        Assert.Equal(0, debt.Revision);
    }

    [Fact]
    public void Edit_metadata_does_not_rewrite_principal_or_repayments()
    {
        var cash = NewAccount();
        var (debt, principal) = Create(account: cash);
        var (repayment, movement) = debt.RecordRepayment(Guid.NewGuid(), 100m, TestData.Today, cash, "Partial", TestData.Now);
        debt.UpdateDetails("  Updated name  ", TestData.Today.AddDays(5), "  Changed  ", TestData.Later);
        Assert.Equal("Updated name", debt.PersonName);
        Assert.Equal("Changed", debt.Notes);
        Assert.Equal(TestData.Today.AddDays(5), debt.DueDate);
        Assert.Equal(1000m, debt.OriginalAmount);
        Assert.Equal(cash.Id, debt.AccountId);
        Assert.Equal(900m, debt.OutstandingAmount);
        Assert.Equal("Money lent to Ali", principal.Description);
        Assert.Equal("Repayment received from Ali", movement.Description);
        Assert.Same(repayment, Assert.Single(debt.Repayments));
        Assert.Throws<DomainException>(() => debt.UpdateDetails("Bad", TestData.Today.AddDays(-1), null, TestData.Later));
        Assert.Equal("Updated name", debt.PersonName);
        Assert.Equal(2, debt.Revision);
    }

    [Theory]
    [InlineData(TransactionType.DebtLent)]
    [InlineData(TransactionType.DebtBorrowed)]
    [InlineData(TransactionType.DebtRepaymentReceived)]
    [InlineData(TransactionType.DebtRepaymentPaid)]
    public void Ordinary_transaction_factory_and_edit_cannot_forge_debt_types(TransactionType type)
    {
        var account = NewAccount();
        var category = TestData.NewCategory(_userId, CategoryType.Expense);
        Assert.Throws<DomainException>(() => Transaction.Create(_userId, type, 1m, TestData.Today, account, null, category, null, null, TestData.Now));
        var ordinary = Transaction.Create(_userId, TransactionType.Expense, 10m, TestData.Today, account, null, category, null, null, TestData.Now);
        Assert.Throws<DomainException>(() => ordinary.Update(type, 1m, TestData.Today, account, null, category, null, null, TestData.Now));
        Assert.Equal(TransactionType.Expense, ordinary.Type);
        Assert.Equal(10m, ordinary.Amount);
        Assert.Null(ordinary.DebtId);
    }

    [Fact]
    public void Protected_debt_movement_cannot_be_edited_or_attached_to_other_sources()
    {
        var cash = NewAccount();
        var (debt, principal) = Create(account: cash);
        var (_, repaymentMovement) = debt.RecordRepayment(Guid.NewGuid(), 50m, TestData.Today, cash, null, TestData.Now);
        var category = TestData.NewCategory(_userId, CategoryType.Expense);
        var recurring = RecurringTransaction.Create(_userId, "Expense", TransactionType.Expense, 50m, cash, category,
            RecurrenceFrequency.Daily, TestData.Today, null, TestData.Now);
        foreach (var movement in new[] { principal, repaymentMovement })
        {
            Assert.Throws<DomainException>(() => movement.Update(TransactionType.Expense, 20m, TestData.Today, cash, null, category, null, null, TestData.Later));
            Assert.Throws<DomainException>(() => movement.AttachToImport(Guid.NewGuid()));
            Assert.Throws<DomainException>(() => movement.AttachToRecurring(recurring, TestData.Today));
            Assert.Equal(debt.Id, movement.DebtId);
            Assert.Null(movement.CategoryId);
            Assert.Null(movement.RecurringTransactionId);
            Assert.Null(movement.ImportBatchId);
        }
    }
}
