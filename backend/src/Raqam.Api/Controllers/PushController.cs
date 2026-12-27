using Microsoft.AspNetCore.Mvc;
using Raqam.Api.Services.Push;
using Raqam.Application.PushNotifications;

namespace Raqam.Api.Controllers;

[ApiController]
[Route("api/v1/push")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PushController(PushSubscriptionService service) : ControllerBase
{
    [HttpGet("configuration")]
    public ActionResult<PushConfigurationResponse> Configuration() => Ok(service.Configuration());

    [HttpPost("subscribe")]
    public async Task<ActionResult<PushRegistrationResponse>> Subscribe(RegisterPushRequest request, CancellationToken ct) =>
        Ok(await service.RegisterAsync(request, ct));

    [HttpPost("status")]
    public async Task<ActionResult<PushRegistrationResponse>> Status(PushEndpointRequest request, CancellationToken ct) =>
        Ok(await service.StatusAsync(request, ct));

    [HttpPost("unsubscribe")]
    public async Task<IActionResult> Unsubscribe(PushEndpointRequest request, CancellationToken ct)
    {
        await service.RemoveAsync(request, ct);
        return NoContent();
    }
}
