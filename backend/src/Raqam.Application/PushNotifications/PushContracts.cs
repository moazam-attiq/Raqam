using System.Security.Cryptography;
using Raqam.Domain.Common;

namespace Raqam.Application.PushNotifications;

public sealed record BrowserPushKeys(string? P256dh, string? Auth);
public sealed record RegisterPushRequest(string? Endpoint, BrowserPushKeys? Keys);
public sealed record PushEndpointRequest(string? Endpoint);
public sealed record PushRegistrationResponse(Guid? Id, bool Registered);
public sealed record PushConfigurationResponse(bool Enabled, bool WorkerEnabled, string? PublicKey);
public sealed record BrowserPushCredentials(string Endpoint, string P256dh, string Auth);

/// <summary>Only HTTPS endpoints belonging to supported browser push providers are accepted.
/// Never send requests to arbitrary user-selected hosts or follow redirects.</summary>
public static class BrowserPushValidation
{
    public const int EndpointMaxLength = 2048;
    public const int ProtectedCredentialsMaxLength = 8192;
    public const int MaxDevicesPerOwner = 10;
    public const int MaxAttempts = 5;
    public static readonly TimeSpan DeliveryWindow = TimeSpan.FromHours(24);

    public static string NormalizeEndpoint(string? endpoint)
    {
        if (string.IsNullOrWhiteSpace(endpoint) || endpoint.Length > EndpointMaxLength || endpoint.Any(char.IsWhiteSpace)
            || !Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps
            || uri.Port != 443 || uri.UserInfo.Length != 0 || uri.Fragment.Length != 0 || uri.AbsolutePath.Length <= 1)
            throw new DomainException("The browser push endpoint is invalid.");

        var host = uri.IdnHost.ToLowerInvariant();
        var supported = host is "fcm.googleapis.com" or "updates.push.services.mozilla.com" or "web.push.apple.com"
            || host.EndsWith(".push.services.mozilla.com", StringComparison.Ordinal)
            || host.EndsWith(".notify.windows.com", StringComparison.Ordinal);
        if (!supported || uri.AbsoluteUri.Length > EndpointMaxLength)
            throw new DomainException("This browser push provider is not supported.");
        return uri.AbsoluteUri;
    }

    // Strict base64url, no padded or alternate encoding. The browser exports these lengths.
    public static bool TryDecode(string? text, int length, out byte[] bytes)
    {
        bytes = [];
        if (string.IsNullOrEmpty(text) || text.Length > 128 || text.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not '-' and not '_')) return false;
        try
        {
            bytes = Convert.FromBase64String(text.Replace('-', '+').Replace('_', '/').PadRight((text.Length + 3) / 4 * 4, '='));
            return bytes.Length == length && Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_') == text;
        }
        catch (FormatException) { return false; }
    }

    public static BrowserPushCredentials Validate(RegisterPushRequest request)
    {
        var endpoint = NormalizeEndpoint(request.Endpoint);
        if (!TryDecode(request.Keys?.P256dh, 65, out var point) || point[0] != 4 || !TryDecode(request.Keys?.Auth, 16, out _))
            throw new DomainException("The browser push encryption keys are invalid.");
        try
        {
            using var ec = ECDiffieHellman.Create(new ECParameters { Curve = ECCurve.NamedCurves.nistP256, Q = new ECPoint { X = point[1..33], Y = point[33..65] } });
        }
        catch (Exception ex) when (ex is CryptographicException or ArgumentException) { throw new DomainException("The browser push encryption keys are invalid."); }
        return new(endpoint, request.Keys!.P256dh!, request.Keys.Auth!);
    }

    public static string HashEndpoint(string endpoint) => Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(endpoint)));
    public static TimeSpan RetryDelay(int attempt) => TimeSpan.FromMinutes(Math.Pow(2, Math.Clamp(attempt - 1, 0, MaxAttempts - 1)));
}

public sealed record PendingPushDelivery(Guid SubscriptionId, Guid NotificationId, string ProtectedCredentials, int Attempts);
public enum PushSendResult { Delivered, Gone, Retry, Rejected }

public interface IPushRepository
{
    Task<Guid?> FindForOwnerAsync(Guid owner, string endpointHash, CancellationToken ct);
    Task<Guid> RegisterAsync(Guid owner, string endpointHash, string protectedCredentials, DateTime now, CancellationToken ct);
    Task RemoveForOwnerAsync(Guid owner, string endpointHash, CancellationToken ct);
    Task RemoveSubscriptionAsync(Guid subscriptionId, CancellationToken ct);
    Task<IReadOnlyList<Guid>> ListSubscribedOwnersAsync(CancellationToken ct);
    Task<IAsyncDisposable?> TryAcquireSweepAsync(CancellationToken ct);
    Task EnqueueAsync(DateTime now, CancellationToken ct);
    Task<IReadOnlyList<PendingPushDelivery>> ListPendingAsync(DateTime now, int limit, CancellationToken ct);
    Task<bool> RecordAttemptAsync(PendingPushDelivery delivery, DateTime nextAttempt, CancellationToken ct);
    Task CompleteAsync(PendingPushDelivery delivery, DateTime now, bool delivered, CancellationToken ct);
    Task PruneAsync(DateTime now, CancellationToken ct);
}
