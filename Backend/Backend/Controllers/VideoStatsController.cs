using Backend.Application.Helpers;
using Backend.Controllers.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
public class VideoStatsController : ControllerBase
{
    private readonly VideoStatsHelper _videoStatsHelper;

    public VideoStatsController(VideoStatsHelper videoStatsHelper)
    {
        _videoStatsHelper = videoStatsHelper;
    }

    [Authorize]
    [HttpGet("api/videos/{videoId:guid}/stats")]
    public async Task<IActionResult> Get(Guid videoId, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _videoStatsHelper.GetVideoStatsAsync(userId.Value, videoId, cancellationToken);
        return result.ToActionResult();
    }
}
