using Backend.Application.Contracts.Videos;
using Backend.Application.Helpers;
using Backend.Controllers.Extensions;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
public class VideoViewsController : ControllerBase
{
    private const int MaxUserAgentLength = 512;

    private readonly VideoViewHelper _videoViewHelper;

    public VideoViewsController(VideoViewHelper videoViewHelper)
    {
        _videoViewHelper = videoViewHelper;
    }

    [HttpPost("api/videos/{videoId:guid}/views/progress")]
    public async Task<IActionResult> RecordProgress(
        Guid videoId,
        [FromBody] ViewProgressRequest request,
        CancellationToken cancellationToken)
    {
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var userAgent = Request.Headers.UserAgent.ToString();
        if (userAgent.Length > MaxUserAgentLength)
        {
            userAgent = userAgent[..MaxUserAgentLength];
        }

        var result = await _videoViewHelper.RecordProgressAsync(
            videoId,
            User.GetUserId(),
            request,
            ipAddress,
            string.IsNullOrEmpty(userAgent) ? null : userAgent,
            cancellationToken);
        return result.ToActionResult();
    }
}
