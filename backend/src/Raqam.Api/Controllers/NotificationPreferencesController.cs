using Microsoft.AspNetCore.Mvc;
using Raqam.Application.Notifications;
using Raqam.Domain.Notifications;

namespace Raqam.Api.Controllers;

[ApiController]
[Route("api/v1/notification-preferences")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class NotificationPreferencesController(NotificationService notifications) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<NotificationSettings>> Get(CancellationToken ct) =>
        Ok(await notifications.GetPreferencesAsync(ct));

    [HttpPut]
    public async Task<ActionResult<NotificationSettings>> Update(UpdateNotificationPreferencesRequest request, CancellationToken ct) =>
        Ok(await notifications.SavePreferencesAsync(request, ct));
}
