using Raqam.Domain.Notifications;

namespace Raqam.Application.Notifications;

public sealed record NotificationQuery(bool UnreadOnly = false, int Page = 1, int PageSize = 20);

public sealed record NotificationResponse(Guid Id, NotificationType Type, string Title, string Message,
    Guid RelatedEntityId, bool IsRead, DateTime CreatedAtUtc, DateTime? ReadAtUtc)
{
    public static NotificationResponse From(Notification notification) => new(notification.Id, notification.Type,
        notification.Title, notification.Message, notification.RelatedEntityId, notification.IsRead,
        notification.CreatedAtUtc, notification.ReadAtUtc);
}

public sealed record NotificationPage(IReadOnlyList<NotificationResponse> Items, int Page, int PageSize,
    int TotalCount, int TotalPages, int UnreadCount);

public sealed record NotificationRefreshResult(int CreatedCount, int UnreadCount);
public sealed record NotificationReadResult(int UnreadCount);

/// <summary>PUT is a full preference profile. Null means a missing required field, not false/zero.</summary>
public sealed record UpdateNotificationPreferencesRequest(
    bool? BudgetWarningEnabled, int? BudgetWarningPercent,
    bool? BudgetLimitEnabled,
    bool? RecurringUpcomingEnabled, int? RecurringLeadDays,
    bool? DebtDueEnabled, int? DebtLeadDays,
    bool? DebtOverdueEnabled,
    bool? SavingsMilestoneEnabled, int? SavingsMilestonePercent)
{
    public NotificationSettings ToSettings() => new(BudgetWarningEnabled!.Value, BudgetWarningPercent!.Value,
        BudgetLimitEnabled!.Value, RecurringUpcomingEnabled!.Value, RecurringLeadDays!.Value,
        DebtDueEnabled!.Value, DebtLeadDays!.Value, DebtOverdueEnabled!.Value,
        SavingsMilestoneEnabled!.Value, SavingsMilestonePercent!.Value);
}
