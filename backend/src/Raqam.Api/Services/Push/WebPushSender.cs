using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;
using Raqam.Application.PushNotifications;
using Raqam.Domain.Common;
using Lib.Net.Http.WebPush;
using Lib.Net.Http.WebPush.Authentication;

namespace Raqam.Api.Services.Push;

public interface IWebPushSender
{
    Task<PushSendResult> SendAsync(PendingPushDelivery delivery, CancellationToken ct);
}

public sealed class WebPushSender(IDataProtectionProvider protection, IOptions<WebPushOptions> options,
    ILogger<WebPushSender> logger) : IWebPushSender, IDisposable
{
    // Subscriptions are capability URLs. Never follow redirects or use an HTTP client
    // logging handler that would record their full URLs.

    private readonly HttpClient http = new(new SocketsHttpHandler
    {
        AllowAutoRedirect = false, UseCookies = false, PooledConnectionLifetime = TimeSpan.FromMinutes(5)
    }) { Timeout = TimeSpan.FromSeconds(15) };

    internal static string Payload(Guid notificationId) =>
        JsonSerializer.Serialize(new { id = notificationId, title = "Raqam", body = "You have a new notification. Open Raqam to view it." });

    public async Task<PushSendResult> SendAsync(PendingPushDelivery delivery, CancellationToken ct)
    {
        BrowserPushCredentials credentials;
        try
        {
            var json = protection.CreateProtector(PushSubscriptionService.ProtectionPurpose).Unprotect(delivery.ProtectedCredentials);
            credentials = JsonSerializer.Deserialize<BrowserPushCredentials>(json) ?? throw new JsonException();
            credentials = BrowserPushValidation.Validate(new(credentials.Endpoint, new(credentials.P256dh, credentials.Auth)));
        }
        catch (Exception ex) when (ex is CryptographicException or JsonException or DomainException)
        {
            logger.LogWarning("Push credentials could not be used ({ExceptionType}).", ex.GetType().Name);
            return PushSendResult.Rejected;
        }
        try
        {
            var settings = options.Value;
            var client = new PushServiceClient(http) { AutoRetryAfter = false };
            using var authentication = new VapidAuthentication(settings.PublicKey, settings.PrivateKey) { Subject = settings.Subject };
            var subscription = new Lib.Net.Http.WebPush.PushSubscription
            {
                Endpoint = credentials.Endpoint,
                Keys = new Dictionary<string, string> { ["p256dh"] = credentials.P256dh, ["auth"] = credentials.Auth }
            };
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(15));
            await client.RequestPushMessageDeliveryAsync(subscription, new PushMessage(Payload(delivery.NotificationId))
                { TimeToLive = 3600 }, authentication, timeout.Token);
            return PushSendResult.Delivered;
        }
        catch (PushServiceClientException ex)
        {
            var status = (int)ex.StatusCode;
            logger.LogWarning("Push provider returned status {StatusCode}.", status);
            return status is 404 or 410 ? PushSendResult.Gone
                : status is 400 or 413 ? PushSendResult.Rejected : PushSendResult.Retry;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex)
        {
            logger.LogWarning("Push delivery failed ({ExceptionType}).", ex.GetType().Name);
            return PushSendResult.Retry;
        }
    }

    public void Dispose() => http.Dispose();
}
