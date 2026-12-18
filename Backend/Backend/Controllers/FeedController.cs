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

    [HttpPost("api/feed/impressions")]
    public async Task<IActionResult> RecordImpressions(
        [FromBody] RecordFeedImpressionsRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _videoFeedHelper.RecordImpressionsAsync(User.GetUserId(), request, cancellationToken);
        return result.ToActionResult();
    }
}
