using Raqam.Application.Budgets;
using Raqam.Application.Notifications;
using Raqam.Domain.Accounts;
using Raqam.Domain.Budgets;
using Raqam.Domain.Categories;
using Raqam.Domain.Common;
using Raqam.Domain.Debts;
using Raqam.Domain.Notifications;
using Raqam.Domain.RecurringTransactions;
using Raqam.Domain.SavingsGoals;
using Raqam.Domain.Transactions;
using Xunit;

namespace Raqam.Api.Tests;

public sealed class NotificationModelTests
{
    private static readonly DateTime Now = new(2026, 12, 27, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Today = new(2026, 12, 27);
    private readonly Guid _owner = Guid.NewGuid();

    private BudgetResponse Plan(Guid id, decimal percent, int month = 12) =>
        new(id, 2026, month, null, 100m, percent, 100m - percent, percent, BudgetStatus.OnTrack, Now, Now, 1);

    private IReadOnlyList<Notification> Evaluate(NotificationSettings? settings = null,
        IReadOnlyList<BudgetResponse>? budgets = null, IReadOnlyList<RecurringTransaction>? recurring = null,
        IReadOnlyList<Debt>? debts = null, IReadOnlyList<SavingsGoal>? goals = null, DateOnly? today = null) =>
        NotificationCandidates.Evaluate(_owner, today ?? Today, Now, settings ?? NotificationSettings.Default,
            budgets ?? [], new Dictionary<Guid, string>(), recurring ?? [], debts ?? [], goals ?? []);

    [Theory]
    [InlineData(79.99, 0)]
    [InlineData(80, 1)]
    [InlineData(99.99, 1)]
    [InlineData(100, 2)]
    [InlineData(120, 2)]
    public void Budget_thresholds_are_inclusive(double spent, int expected)
    {
        Assert.Equal(expected, Evaluate(budgets: [Plan(Guid.NewGuid(), (decimal)spent)]).Count);
    }

    [Fact]
    public void Budget_alert_keys_remain_stable_after_threshold_edit_and_ignore_old_months()
    {
        var id = Guid.NewGuid();
        var before = Evaluate(budgets: [Plan(id, 85m), Plan(Guid.NewGuid(), 125m, 11)]);
        var after = Evaluate(NotificationSettings.Default with { BudgetWarningPercent = 70 }, budgets: [Plan(id, 90m)]);
        Assert.Equal(Assert.Single(before).DeduplicationKey, Assert.Single(after).DeduplicationKey);
        Assert.Empty(Evaluate(NotificationSettings.Default with { BudgetWarningEnabled = false, BudgetLimitEnabled = false },
            budgets: [Plan(id, 120m)]));
    }

    [Fact]
    public void Recurring_window_includes_today_and_boundary_but_not_paused_missed_or_other_owner()
    {
        var account = Account.Create(_owner, "Cash", AccountType.Cash, 1000m, null, Now);
        var category = Category.Create(_owner, "Food", CategoryType.Expense, null, null, null, Now);
        RecurringTransaction Schedule(DateOnly due) => RecurringTransaction.Create(_owner, "Rent", TransactionType.Expense,
            100m, account, category, RecurrenceFrequency.Daily, due, null, Now);
        var today = Schedule(Today);
        var boundary = Schedule(Today.AddDays(3));
        var paused = Schedule(Today.AddDays(1));
        paused.Pause(Now);
        var other = Guid.NewGuid();
        var foreign = RecurringTransaction.Create(other, "Other", TransactionType.Expense, 10m,
            Account.Create(other, "Cash", AccountType.Cash, 500m, null, Now),
            Category.Create(other, "Food", CategoryType.Expense, null, null, null, Now), RecurrenceFrequency.Daily, Today, null, Now);
        var candidates = Evaluate(recurring: [today, boundary, paused, foreign, Schedule(Today.AddDays(-1)), Schedule(Today.AddDays(4))]);
        Assert.Equal(2, candidates.Count);
        Assert.All(candidates, n => Assert.Equal(NotificationType.RecurringUpcoming, n.Type));
        Assert.Contains(candidates, n => n.RelatedEntityId == boundary.Id);
        Assert.Single(Evaluate(NotificationSettings.Default with { RecurringLeadDays = 0 }, recurring: [today, boundary]));
    }

    [Fact]
    public void Debt_due_and_overdue_are_distinct_events_and_settled_or_undated_debts_are_ignored()
    {
        var account = Account.Create(_owner, "Cash", AccountType.Cash, 1000m, null, Now);
        Debt Create(DateOnly? due) => Debt.Create(_owner, Guid.NewGuid(), DebtDirection.Borrowed, "Friend", 100m,
            Today.AddDays(-2), account, due, null, Now).Item1;
        var due = Create(Today);
        var overdue = Create(Today.AddDays(-1));
        var settled = Create(Today);
        settled.RecordRepayment(Guid.NewGuid(), 100m, Today, account, null, Now);
        var generated = Evaluate(debts: [due, overdue, settled, Create(null), Create(Today.AddDays(1))]);
        Assert.Equal(2, generated.Count);
        Assert.Contains(generated, n => n.RelatedEntityId == due.Id && n.Type == NotificationType.DebtDue);
        Assert.Contains(generated, n => n.RelatedEntityId == overdue.Id && n.Type == NotificationType.DebtOverdue);
        var next = Assert.Single(Evaluate(debts: [due], today: Today.AddDays(1)));
        Assert.Equal(NotificationType.DebtOverdue, next.Type);
        Assert.NotEqual(generated.Single(n => n.RelatedEntityId == due.Id).DeduplicationKey, next.DeduplicationKey);
    }

    [Fact]
    public void Savings_threshold_and_completion_are_separate_and_archived_goals_excluded()
    {
        SavingsGoal Goal(decimal saved)
        {
            var goal = SavingsGoal.Create(_owner, "Emergency", 100m, null, null, Now);
            goal.AddContribution(Guid.NewGuid(), saved, Today, null, Now);
            return goal;
        }
        var half = Goal(50m);
        var full = Goal(100m);
        var archived = Goal(100m);
        archived.Archive(Now);
        var items = Evaluate(goals: [half, full, archived, Goal(49.99m)]);
        Assert.Equal(3, items.Count);
        Assert.All(items, n => Assert.Equal(NotificationType.SavingsMilestone, n.Type));
        Assert.Equal(2, items.Count(n => n.RelatedEntityId == full.Id));
        Assert.Empty(Evaluate(NotificationSettings.Default with { SavingsMilestoneEnabled = false }, goals: [half, full]));
    }

    [Theory]
    [InlineData(0, 3, 0, 50)]
    [InlineData(100, 3, 0, 50)]
    [InlineData(80, -1, 0, 50)]
    [InlineData(80, 31, 0, 50)]
    [InlineData(80, 3, 31, 50)]
    [InlineData(80, 3, 0, 100)]
    public void Invalid_preference_ranges_are_rejected(int budget, int recurring, int debt, int savings)
    {
        var invalid = new UpdateNotificationPreferencesRequest(true, budget, true, true, recurring, true, debt, true, true, savings);
        Assert.False(new UpdateNotificationPreferencesRequestValidator().Validate(invalid).IsValid);
        Assert.Throws<DomainException>(() => invalid.ToSettings().Validate());
    }

    [Fact]
    public void Missing_preferences_and_invalid_paging_are_rejected()
    {
        Assert.False(new UpdateNotificationPreferencesRequestValidator().Validate(
            new UpdateNotificationPreferencesRequest(null, null, null, null, null, null, null, null, null, null)).IsValid);
        Assert.True(new NotificationQueryValidator().Validate(new NotificationQuery()).IsValid);
        Assert.False(new NotificationQueryValidator().Validate(new NotificationQuery(Page: 0)).IsValid);
        Assert.False(new NotificationQueryValidator().Validate(new NotificationQuery(PageSize: 101)).IsValid);
    }
}
