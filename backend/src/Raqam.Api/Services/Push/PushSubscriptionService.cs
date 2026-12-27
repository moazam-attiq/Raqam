using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;
using Raqam.Application.Common;
using Raqam.Application.PushNotifications;
using Raqam.Domain.Common;

namespace Raqam.Api.Services.Push;

public sealed class PushSubscriptionService(IPushRepository repository, ICurrentUser user,
    IDataProtectionProvider protection, IOptions<WebPushOptions> options, TimeProvider clock)
{
    internal const string ProtectionPurpose = "Raqam.WebPush.Subscription.v1";

    public PushConfigurationResponse Configuration() => new(options.Value.Enabled, options.Value.WorkerEnabled,
        options.Value.Enabled ? options.Value.PublicKey : null);

    public async Task<PushRegistrationResponse> RegisterAsync(RegisterPushRequest request, CancellationToken ct)
    {
        if (!options.Value.Enabled) throw new DomainException("Web push is not enabled on the server.");
        var credentials = BrowserPushValidation.Validate(request);
        var encrypted = protection.CreateProtector(ProtectionPurpose).Protect(JsonSerializer.Serialize(credentials));
        var id = await repository.RegisterAsync(user.UserId, BrowserPushValidation.HashEndpoint(credentials.Endpoint), encrypted, clock.GetUtcNow().UtcDateTime, ct);
        return new(id, true);
    }

    public async Task<PushRegistrationResponse> StatusAsync(PushEndpointRequest request, CancellationToken ct)
    {
        var id = await repository.FindForOwnerAsync(user.UserId, BrowserPushValidation.HashEndpoint(BrowserPushValidation.NormalizeEndpoint(request.Endpoint)), ct);
        return new(id, id.HasValue);
    }

    public Task RemoveAsync(PushEndpointRequest request, CancellationToken ct) =>
        repository.RemoveForOwnerAsync(user.UserId, BrowserPushValidation.HashEndpoint(BrowserPushValidation.NormalizeEndpoint(request.Endpoint)), ct);
}
