using Backend.Application.Contracts.Comments;
using Backend.Application.Helpers;
using Microsoft.EntityFrameworkCore;
using Backend.Application.Contracts.Studio;
using Backend.Application.Studio;
using Backend.Controllers.Extensions;
using Backend.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("api/studio")]
public class StudioController : ControllerBase
{
    [HttpGet("content")]
    public async Task<IActionResult> GetContent([FromServices] StudioContentService service, CancellationToken token)
    {
        if (User.GetUserId() is not { } ownerId) return Unauthorized();
        return (await service.ReadAsync(ownerId, token)).ToActionResult();
    }

    [HttpGet("analytics")]
    public async Task<IActionResult> GetAnalytics([FromServices] StudioAnalyticsService service,
        [FromQuery] string period = "28", CancellationToken token = default)
    {
        if (User.GetUserId() is not { } ownerId) return Unauthorized();
        return (await service.ReadAsync(ownerId, period, token)).ToActionResult();
    }

    [HttpGet("analytics/audience")]
    public async Task<IActionResult> GetAudience([FromServices] StudioAudienceService service,
        [FromQuery] string period = "28", CancellationToken token = default)
    {
        if (User.GetUserId() is not { } ownerId) return Unauthorized();
        return (await service.ReadAsync(ownerId, period, token)).ToActionResult();
    }

    [HttpGet("analytics/reach")]
    public async Task<IActionResult> GetReach([FromServices] StudioReachService service,
        [FromQuery] string period = "28", CancellationToken token = default)
    {
        if (User.GetUserId() is not { } ownerId) return Unauthorized();
        return (await service.ReadAsync(ownerId, period, token)).ToActionResult();
    }

    [HttpGet("analytics/content")]
    public async Task<IActionResult> GetContentAnalytics([FromServices] StudioPublicationAnalyticsService service,
        [FromQuery] string period = "28", [FromQuery] VideoContentType? contentType = null,
        [FromQuery] string sort = "views", [FromQuery] int page = 1, [FromQuery] int limit = 12,
        CancellationToken token = default)
    {
        if (User.GetUserId() is not { } ownerId) return Unauthorized();
        return (await service.ReadAsync(ownerId, period, contentType, sort, page, limit, token)).ToActionResult();
    }

    [HttpGet("analytics/content/{id:guid}")]
    public async Task<IActionResult> GetPublicationAnalytics(Guid id, [FromServices] StudioPublicationAnalyticsService service,
        [FromQuery] string period = "28", CancellationToken token = default)
    {
        if (User.GetUserId() is not { } ownerId) return Unauthorized();
        return (await service.ReadPublicationAsync(ownerId, id, period, token)).ToActionResult();
    }

    [HttpGet("comments")]
    public async Task<IActionResult> GetComments([FromServices] StudioCommentsService service,
        [FromQuery] int page = 1, [FromQuery] int limit = 20, [FromQuery] Guid? focus = null,
        [FromQuery] string? search = null, [FromQuery] VideoContentType? contentType = null,
        [FromQuery] string status = "published", [FromQuery] string reply = "all", [FromQuery] string sort = "new",
        CancellationToken token = default)
    {
        if (User.GetUserId() is not { } ownerId) return Unauthorized();
        var filters = new StudioCommentFilters(search, contentType, status, reply, sort);
        return (await service.ReadAsync(ownerId, page, limit, focus, token, filters)).ToActionResult();
    }

    [HttpGet("comments/{id:guid}/replies")]
    public async Task<IActionResult> GetCommentReplies(Guid id, [FromServices] StudioCommentsService service,
        [FromServices] CommentHelper comments, [FromQuery] int? limit, [FromQuery] string? cursor,
        CancellationToken token)
    {
        if (User.GetUserId() is not { } ownerId) return Unauthorized();
        var allowed = await service.ForOwnerAsync(ownerId, token);
        if (!await allowed.AnyAsync(item => item.Id == id, token)) return NotFound();
        return (await comments.GetRepliesAsync(id, ownerId, limit, cursor, token)).ToActionResult();
    }

    [HttpPost("comments/{id:guid}/replies")]
    public async Task<IActionResult> ReplyToComment(Guid id, [FromServices] StudioCommentsService service,
        [FromServices] CommentHelper comments, [FromBody] CreateCommentReplyRequest request, CancellationToken token)
    {
        if (User.GetUserId() is not { } ownerId) return Unauthorized();
        var allowed = await service.ForOwnerAsync(ownerId, token);
        if (!await allowed.AnyAsync(item => item.Id == id && !item.IsDeleted, token)) return NotFound();
        return (await comments.CreateReplyAsync(id, request, ownerId, token)).ToActionResult();
    }

    [HttpDelete("comments/{id:guid}")]
    public async Task<IActionResult> DeleteComment(Guid id, [FromServices] StudioCommentsService service,
        [FromServices] CommentHelper comments, CancellationToken token)
    {
        if (User.GetUserId() is not { } ownerId) return Unauthorized();
        var allowed = await service.ForOwnerAsync(ownerId, token);
        var result = await comments.ModerateDeleteAsync(allowed, id, token);
        return result.IsSuccess ? NoContent() : result.ToActionResult();
    }
}
