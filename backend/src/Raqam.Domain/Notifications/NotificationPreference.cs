using Raqam.Domain.Common;

namespace Raqam.Domain.Notifications;

/// <summary>One complete profile; the same defaults apply before a user saves one.</summary>
public sealed record NotificationSettings(
    bool BudgetWarningEnabled, int BudgetWarningPercent,
    bool BudgetLimitEnabled,
    bool RecurringUpcomingEnabled, int RecurringLeadDays,
    bool DebtDueEnabled, int DebtLeadDays,
    bool DebtOverdueEnabled,
    bool SavingsMilestoneEnabled, int SavingsMilestonePercent)
{
    public static NotificationSettings Default { get; } = new(true, 80, true, true, 3, true, 0, true, true, 50);

    public void Validate()
    {
        if (BudgetWarningPercent is < 1 or > 99 || SavingsMilestonePercent is < 1 or > 99)
            throw new DomainException("Choose a milestone percentage between 1 and 99.");
        if (RecurringLeadDays is < 0 or > 30 || DebtLeadDays is < 0 or > 30)
            throw new DomainException("Choose a reminder lead time between 0 and 30 days.");
    }
}

/// <summary>Persisted one row per owner. The whole preference profile is replaced atomically.</summary>
public sealed class NotificationPreference
{
    private NotificationPreference() { }

    public Guid UserId { get; private set; }
    public bool BudgetWarningEnabled { get; private set; }
    public int BudgetWarningPercent { get; private set; }
    public bool BudgetLimitEnabled { get; private set; }
    public bool RecurringUpcomingEnabled { get; private set; }
    public int RecurringLeadDays { get; private set; }
    public bool DebtDueEnabled { get; private set; }
    public int DebtLeadDays { get; private set; }
    public bool DebtOverdueEnabled { get; private set; }
    public bool SavingsMilestoneEnabled { get; private set; }
    public int SavingsMilestonePercent { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    public NotificationSettings ToSettings() => new(BudgetWarningEnabled, BudgetWarningPercent,
        BudgetLimitEnabled, RecurringUpcomingEnabled, RecurringLeadDays, DebtDueEnabled, DebtLeadDays,
        DebtOverdueEnabled, SavingsMilestoneEnabled, SavingsMilestonePercent);
}
