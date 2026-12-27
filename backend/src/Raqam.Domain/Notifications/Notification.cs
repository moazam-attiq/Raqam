using Raqam.Domain.Common;

namespace Raqam.Domain.Notifications;

public enum NotificationType
{
    BudgetWarning,
    BudgetLimit,
    RecurringUpcoming,
    DebtDue,
    DebtOverdue,
    SavingsMilestone,
}

/// <summary>A historical notification snapshot, independent of later changes to the referenced record.</summary>
public sealed class Notification
{
    public const int KeyMaxLength = 120;
    public const int TitleMaxLength = 100;
    public const int MessageMaxLength = 800;

    private Notification() { }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public NotificationType Type { get; private set; }
    public string Title { get; private set; } = "";
    public string Message { get; private set; } = "";
    public Guid RelatedEntityId { get; private set; }
    public string DeduplicationKey { get; private set; } = "";
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? ReadAtUtc { get; private set; }
    public bool IsRead => ReadAtUtc.HasValue;

    public static Notification Create(Guid userId, NotificationType type, string title, string message,
        Guid relatedEntityId, string key, DateTime createdAtUtc)
    {
        if (userId == Guid.Empty || relatedEntityId == Guid.Empty || !Enum.IsDefined(type))
            throw new DomainException("Invalid notification identity.");
        if (createdAtUtc.Kind != DateTimeKind.Utc)
            throw new DomainException("Notification time must be UTC.");
        if (string.IsNullOrWhiteSpace(key) || key.Length > KeyMaxLength ||
            string.IsNullOrWhiteSpace(title) || title.Length > TitleMaxLength ||
            string.IsNullOrWhiteSpace(message) || message.Length > MessageMaxLength)
            throw new DomainException("Invalid notification content.");

        return new Notification
        {
            Id = Guid.NewGuid(), UserId = userId, Type = type, Title = title, Message = message,
            RelatedEntityId = relatedEntityId, DeduplicationKey = key, CreatedAtUtc = createdAtUtc,
        };
    }
}
