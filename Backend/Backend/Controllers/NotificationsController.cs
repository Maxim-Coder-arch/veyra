using Backend.Application.Contracts.Notifications;
using Backend.Application.Notifications;
using Backend.Controllers.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("api/users/me/notifications")]
public sealed class NotificationsController(NotificationInbox inbox) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? cursor, [FromQuery] int? limit, CancellationToken token) =>
        User.GetUserId() is { } id
            ? (await inbox.ListAsync(id, cursor, limit, token)).ToActionResult()
            : Unauthorized();

    [HttpGet("unread-count")]
    public async Task<IActionResult> UnreadCount(CancellationToken token) =>
        User.GetUserId() is { } id ? Ok(new { count = await inbox.UnreadCountAsync(id, token) }) : Unauthorized();

    [HttpPut("read")]
    public async Task<IActionResult> Read(ReadNotificationsRequest request, CancellationToken token)
    {
        if (User.GetUserId() is not { } id) return Unauthorized();
        if (request.Ids is not { Count: > 0 and <= NotificationInbox.MaximumBatchSize } ids || ids.Contains(Guid.Empty))
        {
            return BadRequest(new { message = "Укажите от 1 до 100 идентификаторов уведомлений." });
        }

        return Ok(new { updated = await inbox.ReadAsync(id, ids, token) });
    }

    [HttpPut("read-all")]
    public async Task<IActionResult> ReadAll(CancellationToken token) =>
        User.GetUserId() is { } id ? Ok(new { updated = await inbox.ReadAsync(id, null, token) }) : Unauthorized();

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken token)
    {
        if (User.GetUserId() is not { } recipientId) return Unauthorized();
        return await inbox.DeleteAsync(recipientId, id, token) ? NoContent() : NotFound();
    }
}
