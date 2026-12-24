using System.Text;
using Backend.Application.Contracts.Videos;
using Backend.Application.Helpers;
using Backend.Controllers.Extensions;
using Backend.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Backend.Controllers;

[ApiController]
public class VideoPlaybackController(VideoPlaybackHelper playback) : ControllerBase
{
    private const string PlaylistContentType = "application/vnd.apple.mpegurl";

    [HttpPost("api/videos/{videoId:guid}/playback-sessions")]
    public async Task<IActionResult> CreateSession(
        Guid videoId,
        [FromQuery] VideoViewSource? source,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] CreatePlaybackSessionRequest? request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        Guid? anonymousViewerId = null;
        if (userId == null && request?.AnonymousViewerId is { } value)
        {
            if (value.Length != 36 || !Guid.TryParseExact(value, "D", out var parsed) || parsed == Guid.Empty)
            {
                return BadRequest(new { message = "Недопустимый идентификатор анонимного зрителя" });
            }

            anonymousViewerId = parsed;
        }

        var result = await playback.CreateSessionAsync(videoId, userId, source, cancellationToken, anonymousViewerId);
        return result.ToActionResult();
    }

    [HttpGet("api/videos/{videoId:guid}/playback/{sessionId:guid}/master.m3u8")]
    public async Task<IActionResult> GetMaster(
        Guid videoId,
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        var result = await playback.GetMasterPlaylistAsync(videoId, sessionId, cancellationToken);
        if (!result.IsSuccess || result.Data == null)
        {
            return result.ToActionResult();
        }

        return Content(result.Data, PlaylistContentType, Encoding.UTF8);
    }

    [HttpGet("api/videos/{videoId:guid}/playback/{sessionId:guid}/{quality}/playlist.m3u8")]
    public async Task<IActionResult> GetVariantPlaylist(
        Guid videoId,
        Guid sessionId,
        string quality,
        CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        var result = await playback.GetVariantPlaylistAsync(videoId, sessionId, quality, cancellationToken);
        if (!result.IsSuccess || result.Data == null)
        {
            return result.ToActionResult();
        }

        return Content(result.Data, PlaylistContentType, Encoding.UTF8);
    }
}
