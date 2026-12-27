namespace Raqam.Domain.PushNotifications;

/// <summary>One opt-in browser subscription. Endpoint and browser keys are encrypted together;
/// only a deterministic digest of the validated endpoint is used for lookup/uniqueness.</summary>
public sealed class PushSubscription
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string EndpointHash { get; private set; } = "";
    public string ProtectedCredentials { get; private set; } = "";
    public DateTime RegisteredAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }
}

/// <summary>Durable per-device delivery state; a notification is queued at most once per subscription.</summary>
public sealed class PushDelivery
{
    public Guid SubscriptionId { get; private set; }
    public Guid NotificationId { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public int Attempts { get; private set; }
    public DateTime NextAttemptAtUtc { get; private set; }
    public DateTime? CompletedAtUtc { get; private set; }
    public DateTime? DeliveredAtUtc { get; private set; }
}
