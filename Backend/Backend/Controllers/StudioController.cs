using Backend.Application.Studio;
using Backend.Controllers.Extensions;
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

    [HttpGet("comments")]
    public async Task<IActionResult> GetComments([FromServices] StudioCommentsService service,
        [FromQuery] int page = 1, [FromQuery] int limit = 20, [FromQuery] Guid? focus = null,
        CancellationToken token = default)
    {
        if (User.GetUserId() is not { } ownerId) return Unauthorized();
        return (await service.ReadAsync(ownerId, page, limit, focus, token)).ToActionResult();
    }
}
