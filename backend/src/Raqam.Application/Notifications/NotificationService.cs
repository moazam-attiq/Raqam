using Raqam.Application.Common;
using Raqam.Domain.Notifications;

namespace Raqam.Application.Notifications;

public sealed class NotificationService(INotificationRepository notifications, NotificationEvaluator evaluator,
    ICurrentUser currentUser, TimeProvider clock)
{
    public Task<NotificationPage> ListAsync(NotificationQuery query, CancellationToken ct) =>
        notifications.ListAsync(currentUser.UserId, query, ct);

    public async Task<NotificationSettings> GetPreferencesAsync(CancellationToken ct) =>
        await notifications.FindSettingsAsync(currentUser.UserId, ct) ?? NotificationSettings.Default;

    public async Task<NotificationSettings> SavePreferencesAsync(UpdateNotificationPreferencesRequest request, CancellationToken ct)
    {
        var settings = request.ToSettings();
        settings.Validate();
        await notifications.SaveSettingsAsync(currentUser.UserId, settings, clock.GetUtcNow().UtcDateTime, ct);
        return settings;
    }

    public Task<NotificationRefreshResult> RefreshAsync(CancellationToken ct) =>
        evaluator.RefreshForOwnerAsync(currentUser.UserId, ct);

    public async Task<NotificationReadResult> MarkReadAsync(Guid id, CancellationToken ct)
    {
        if (!await notifications.MarkReadAsync(currentUser.UserId, id, clock.GetUtcNow().UtcDateTime, ct))
            throw new NotFoundException("Notification was not found.");
        return new(await notifications.CountUnreadAsync(currentUser.UserId, ct));
    }

    public async Task<NotificationReadResult> MarkAllReadAsync(CancellationToken ct)
    {
        await notifications.MarkAllReadAsync(currentUser.UserId, clock.GetUtcNow().UtcDateTime, ct);
        return new(await notifications.CountUnreadAsync(currentUser.UserId, ct));
    }
}
