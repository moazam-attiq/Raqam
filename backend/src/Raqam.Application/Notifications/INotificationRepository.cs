using Raqam.Domain.Notifications;

namespace Raqam.Application.Notifications;

public interface INotificationRepository
{
    Task<NotificationPage> ListAsync(Guid owner, NotificationQuery query, CancellationToken ct);
    Task<int> CountUnreadAsync(Guid owner, CancellationToken ct);
    Task<int> InsertNewAsync(Guid owner, IReadOnlyList<Notification> candidates, CancellationToken ct);
    Task<bool> MarkReadAsync(Guid owner, Guid id, DateTime now, CancellationToken ct);
    Task MarkAllReadAsync(Guid owner, DateTime now, CancellationToken ct);
    Task<NotificationSettings?> FindSettingsAsync(Guid owner, CancellationToken ct);
    Task SaveSettingsAsync(Guid owner, NotificationSettings settings, DateTime now, CancellationToken ct);
}
