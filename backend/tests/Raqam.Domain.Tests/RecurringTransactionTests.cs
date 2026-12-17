using Raqam.Domain.Accounts;
using Raqam.Domain.Categories;
using Raqam.Domain.Common;
using Raqam.Domain.RecurringTransactions;
using Raqam.Domain.Transactions;
using Xunit;

namespace Raqam.Domain.Tests;

public class RecurringTransactionTests
{
    private readonly Guid _owner = TestData.NewUserId();
    private Account Account() => TestData.NewAccount(_owner);
    private Category Expense() => TestData.NewCategory(_owner, CategoryType.Expense);
    private Category Income() => TestData.NewCategory(_owner, CategoryType.Income);
    private RecurringTransaction Create(
        DateOnly? start = null, DateOnly? end = null,
        RecurrenceFrequency frequency = RecurrenceFrequency.Monthly,
        TransactionType type = TransactionType.Expense, decimal amount = 100m,
        string? name = " Internet bill ", Account? account = null, Category? category = null) =>
        RecurringTransaction.Create(_owner, name, type, amount, account ?? Account(),
            category ?? Expense(), frequency, start ?? TestData.Today, end, TestData.Now);

    [Fact]
    public void A_template_starts_active_with_its_first_occurrence()
    {
        var account = Account();
        var category = Expense();
        var schedule = Create(account: account, category: category);

        Assert.NotEqual(Guid.Empty, schedule.Id);
        Assert.Equal(_owner, schedule.UserId);
        Assert.Equal("Internet bill", schedule.Name);
        Assert.Equal(100m, schedule.Amount);
        Assert.Equal(account.Id, schedule.AccountId);
        Assert.Equal(category.Id, schedule.CategoryId);
        Assert.Equal(RecurringStatus.Active, schedule.Status);
        Assert.Equal(TestData.Today, schedule.NextOccurrenceDate);
        Assert.Null(schedule.LastGeneratedOccurrence);
        Assert.Null(schedule.LastResolvedOccurrence);
        Assert.Equal(TestData.Now, schedule.CreatedAtUtc);
    }

    [Fact]
    public void Supports_income_with_an_income_category()
    {
        Assert.Equal(TransactionType.Income, Create(type: TransactionType.Income, category: Income()).Type);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-10")]
    [InlineData("10.123")]
    [InlineData("10000000000000000")]
    public void Enforces_money_rules(string amount) =>
        Assert.Throws<DomainException>(() => Create(amount: TestData.Amount(amount)));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void Requires_a_name(string? name) =>
        Assert.Throws<DomainException>(() => Create(name: name));

    [Fact]
    public void Rejects_transfers_and_wrong_category_type()
    {
        Assert.Throws<DomainException>(() => Create(type: TransactionType.Transfer));
        Assert.Throws<DomainException>(() => Create(type: TransactionType.Income));
        Assert.Throws<DomainException>(() => Create(category: Income()));
    }

    [Fact]
    public void Rejects_foreign_and_archived_references()
    {
        Assert.Throws<DomainException>(() => Create(account: TestData.NewAccount(Guid.NewGuid())));
        Assert.Throws<DomainException>(() => Create(category: TestData.NewCategory(Guid.NewGuid(), CategoryType.Expense)));
        var account = Account();
        account.Archive(TestData.Now);
        Assert.Throws<DomainException>(() => Create(account: account));
        var category = Expense();
        category.Archive(TestData.Now);
        Assert.Throws<DomainException>(() => Create(category: category));
    }

    [Fact]
    public void Allows_future_start_and_inclusive_end_but_rejects_invalid_dates()
    {
        var tomorrow = TestData.Today.AddDays(1);
        var schedule = Create(start: tomorrow, end: tomorrow);
        Assert.Equal(tomorrow, schedule.NextOccurrenceDate);
        Assert.False(schedule.CanGenerateAutomatically(TestData.Today));
        Assert.Throws<DomainException>(() => Create(start: default(DateOnly)));
        Assert.Throws<DomainException>(() => Create(end: TestData.Today.AddDays(-1)));
    }

    [Fact]
    public void Today_generates_once_and_advances_keeping_the_monthly_anchor()
    {
        var january = new DateOnly(2026, 1, 31);
        var schedule = Create(start: january);
        Assert.True(schedule.CanGenerateAutomatically(january));

        schedule.MarkGenerated(january, january, false, TestData.Now);
        Assert.Equal(january, schedule.LastResolvedOccurrence);
        Assert.Equal(january, schedule.LastGeneratedOccurrence);
        Assert.Equal(new DateOnly(2026, 2, 28), schedule.NextOccurrenceDate);
        Assert.False(schedule.CanGenerateAutomatically(january));
        Assert.Throws<DomainException>(() => schedule.MarkGenerated(january, january, false, TestData.Now));

        var february = schedule.NextOccurrenceDate!.Value;
        schedule.MarkGenerated(february, february, false, TestData.Now);
        Assert.Equal(new DateOnly(2026, 3, 31), schedule.NextOccurrenceDate);
    }

    [Fact]
    public void Missed_occurrences_require_explicit_review_oldest_first()
    {
        var start = TestData.Today.AddDays(-2);
        var schedule = Create(start: start, frequency: RecurrenceFrequency.Daily);
        Assert.True(schedule.NeedsReview(TestData.Today));
        Assert.False(schedule.CanGenerateAutomatically(TestData.Today));
        Assert.Throws<DomainException>(() => schedule.MarkGenerated(start, TestData.Today, false, TestData.Now));
        Assert.Throws<DomainException>(() => schedule.MarkGenerated(TestData.Today, TestData.Today, true, TestData.Now));

        schedule.MarkGenerated(start, TestData.Today, true, TestData.Now);
        schedule.Skip(start.AddDays(1), TestData.Today, TestData.Later);
        Assert.Equal(start, schedule.LastGeneratedOccurrence);
        Assert.Equal(start.AddDays(1), schedule.LastResolvedOccurrence);
        Assert.True(schedule.CanGenerateAutomatically(TestData.Today));
    }

    [Fact]
    public void Future_occurrences_cannot_be_generated_or_skipped()
    {
        var tomorrow = TestData.Today.AddDays(1);
        var schedule = Create(start: tomorrow);
        Assert.Throws<DomainException>(() => schedule.MarkGenerated(tomorrow, TestData.Today, true, TestData.Now));
        Assert.Throws<DomainException>(() => schedule.Skip(tomorrow, TestData.Today, TestData.Now));
        Assert.Equal(tomorrow, schedule.NextOccurrenceDate);
    }

    [Fact]
    public void Pause_and_resume_preserve_review_dates_without_posting()
    {
        var schedule = Create();
        schedule.Pause(TestData.Now);
        schedule.Pause(TestData.Later);
        Assert.Equal(RecurringStatus.Paused, schedule.Status);
        Assert.False(schedule.CanGenerateAutomatically(TestData.Today));
        Assert.Throws<DomainException>(() => schedule.MarkGenerated(TestData.Today, TestData.Today, true, TestData.Now));
        Assert.Throws<DomainException>(() => schedule.Skip(TestData.Today, TestData.Today, TestData.Now));

        schedule.Resume(TestData.Later);
        Assert.Equal(RecurringStatus.Active, schedule.Status);
        Assert.Equal(TestData.Today, schedule.NextOccurrenceDate);
        Assert.True(schedule.NeedsReview(TestData.Today.AddDays(1)));
    }

    [Fact]
    public void Cancel_is_terminal_and_keeps_the_last_generated_date()
    {
        var schedule = Create();
        schedule.MarkGenerated(TestData.Today, TestData.Today, false, TestData.Now);
        var next = schedule.NextOccurrenceDate!.Value;
        schedule.Cancel(TestData.Later);
        schedule.Cancel(TestData.Later);
        Assert.Equal(RecurringStatus.Cancelled, schedule.Status);
        Assert.Equal(TestData.Today, schedule.LastGeneratedOccurrence);
        Assert.Null(schedule.NextOccurrenceDate);
        Assert.Throws<DomainException>(() => schedule.Resume(TestData.Later));
        Assert.Throws<DomainException>(() => schedule.MarkGenerated(next, next, true, TestData.Later));
    }

    [Fact]
    public void Final_occurrence_completes_schedule_inclusively()
    {
        var schedule = Create(end: TestData.Today);
        schedule.MarkGenerated(TestData.Today, TestData.Today, false, TestData.Now);
        Assert.Equal(RecurringStatus.Completed, schedule.Status);
        Assert.Null(schedule.NextOccurrenceDate);
        Assert.Throws<DomainException>(() => schedule.Resume(TestData.Later));
    }

    [Fact]
    public void Editing_cadence_can_never_rewind_the_resolved_watermark()
    {
        var schedule = Create(frequency: RecurrenceFrequency.Daily);
        schedule.MarkGenerated(TestData.Today, TestData.Today, false, TestData.Now);
        schedule.Skip(TestData.Today.AddDays(1), TestData.Today.AddDays(1), TestData.Now);

        var newStart = TestData.Today.AddDays(-7);
        schedule.Update("Changed", TransactionType.Expense, 200m, Account(), Expense(),
            RecurrenceFrequency.Weekly, newStart, null, TestData.Later);

        Assert.Equal(TestData.Today.AddDays(7), schedule.NextOccurrenceDate);
        Assert.Equal(TestData.Today.AddDays(1), schedule.LastResolvedOccurrence);
        Assert.Equal(TestData.Today, schedule.LastGeneratedOccurrence);
        Assert.Equal(200m, schedule.Amount);
        Assert.Equal(TestData.Later, schedule.UpdatedAtUtc);
        Assert.Throws<DomainException>(() => schedule.MarkGenerated(TestData.Today, TestData.Today, true, TestData.Now));
    }

    [Fact]
    public void Invalid_edit_leaves_schedule_unchanged()
    {
        var schedule = Create();
        Assert.Throws<DomainException>(() => schedule.Update("Changed", TransactionType.Income, 900m,
            Account(), Expense(), RecurrenceFrequency.Daily, TestData.Today, null, TestData.Later));
        Assert.Equal("Internet bill", schedule.Name);
        Assert.Equal(100m, schedule.Amount);
        Assert.Equal(TestData.Now, schedule.UpdatedAtUtc);
        Assert.Equal(RecurrenceFrequency.Monthly, schedule.Frequency);
    }
}
