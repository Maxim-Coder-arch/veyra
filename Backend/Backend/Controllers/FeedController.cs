using Backend.Application.Contracts.Feed;
using Backend.Application.Helpers;
using Backend.Controllers.Extensions;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
public class FeedController : ControllerBase
{
    private readonly VideoFeedHelper _videoFeedHelper;

    public FeedController(VideoFeedHelper videoFeedHelper)
    {
        _videoFeedHelper = videoFeedHelper;
    }

    [HttpGet("api/feed/home")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> GetHome(
        [FromQuery] string? cursor,
        [FromQuery] Guid? feedSessionId,
        [FromQuery] Guid? categoryId,
        CancellationToken cancellationToken)
    {
        var result = await _videoFeedHelper.GetHomeAsync(User.GetUserId(), cursor, feedSessionId, categoryId, cancellationToken);
        return result.ToActionResult();
    }

    [HttpPost("api/feed/impressions")]
    public async Task<IActionResult> RecordImpressions(
        [FromBody] RecordFeedImpressionsRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _videoFeedHelper.RecordImpressionsAsync(User.GetUserId(), request, cancellationToken);
        return result.ToActionResult();
    }

    [HttpPost("api/feed/clicks")]
    public async Task<IActionResult> RecordClick(
        [FromBody] RecordFeedClickRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _videoFeedHelper.RecordClickAsync(User.GetUserId(), request, cancellationToken);
        return result.ToActionResult();
    }
}
