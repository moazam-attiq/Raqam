using Microsoft.AspNetCore.Mvc;
using Raqam.Application.Notifications;

namespace Raqam.Api.Controllers;

[ApiController]
[Route("api/v1/notifications")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class NotificationsController(NotificationService notifications) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<NotificationPage>> List([FromQuery] NotificationQuery query, CancellationToken ct) =>
        Ok(await notifications.ListAsync(query, ct));

    [HttpPost("refresh")]
    public async Task<ActionResult<NotificationRefreshResult>> Refresh(CancellationToken ct) =>
        Ok(await notifications.RefreshAsync(ct));

    [HttpPost("{id:guid}/read")]
    public async Task<ActionResult<NotificationReadResult>> MarkRead(Guid id, CancellationToken ct) =>
        Ok(await notifications.MarkReadAsync(id, ct));

    [HttpPost("read-all")]
    public async Task<ActionResult<NotificationReadResult>> MarkAllRead(CancellationToken ct) =>
        Ok(await notifications.MarkAllReadAsync(ct));
}
