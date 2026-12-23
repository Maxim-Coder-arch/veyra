using Backend.Application.Contracts.Videos;
using Backend.Application.Helpers;
using Backend.Controllers.Extensions;
using Backend.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
[Route("api/videos")]
public class VideoController : ControllerBase
{
    private readonly VideoHelper _videoHelper;
    private readonly VideoFeedHelper _videoFeedHelper;
    private readonly VideoWatchHelper _videoWatchHelper;
    private readonly VideoRelatedHelper _videoRelatedHelper;

    public VideoController(
        VideoHelper videoHelper,
        VideoFeedHelper videoFeedHelper,
        VideoWatchHelper videoWatchHelper,
        VideoRelatedHelper videoRelatedHelper)
    {
        _videoHelper = videoHelper;
        _videoFeedHelper = videoFeedHelper;
        _videoWatchHelper = videoWatchHelper;
        _videoRelatedHelper = videoRelatedHelper;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] int? limit,
        [FromQuery] string? cursor,
        [FromQuery] Guid? feedSessionId,
        [FromQuery] VideoViewSource? source,
        [FromQuery] VideoContentType? contentType,
        [FromQuery] Guid? channelId,
        [FromQuery] Guid? categoryId,
        CancellationToken cancellationToken)
    {
        var result = await _videoFeedHelper.GetFeedAsync(
            User.GetUserId(),
            limit,
            cursor,
            feedSessionId,
            source,
            contentType,
            channelId,
            categoryId,
            cancellationToken);
        return result.ToActionResult();
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _videoHelper.GetByIdAsync(id, User.GetUserId(), cancellationToken);
        return result.ToActionResult();
    }

    [HttpGet("{id:guid}/watch")]
    public async Task<IActionResult> GetWatchPage(Guid id, CancellationToken cancellationToken)
    {
        var result = await _videoWatchHelper.GetWatchPageAsync(id, User.GetUserId(), cancellationToken);
        return result.ToActionResult();
    }

    [HttpGet("{id:guid}/related")]
    public async Task<IActionResult> GetRelated(
        Guid id,
        [FromQuery] int? limit,
        [FromQuery] string? cursor,
        CancellationToken cancellationToken)
    {
        var result = await _videoRelatedHelper.GetRelatedAsync(
            id,
            User.GetUserId(),
            limit,
            cursor,
            cancellationToken);
        return result.ToActionResult();
    }

    [Authorize]
    [HttpGet("my")]
    public async Task<IActionResult> GetMy(
        [FromQuery] int page,
        [FromQuery] int pageSize,
        [FromQuery] Guid? categoryId,
        [FromQuery] string? sort,
        CancellationToken cancellationToken,
        [FromQuery] string? status = null,
        [FromQuery] string? search = null,
        [FromQuery] VideoContentType? contentType = null,
        [FromQuery] VideoVisibility? visibility = null)
    {
        var userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _videoHelper.GetMyAsync(
            userId.Value,
            page,
            pageSize,
            categoryId,
            sort,
            cancellationToken,
            status,
            search,
            contentType,
            visibility);

        return result.ToActionResult();
    }

    [Authorize]
    [HttpGet("my/{id:guid}")]
    public async Task<IActionResult> GetMyById(Guid id, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _videoHelper.GetMyByIdAsync(userId.Value, id, cancellationToken);
        return result.ToActionResult();
    }

    // Исходный файл видео загружается только через Multipart Upload flow (POST /api/videos/uploads):
    // создание видео с произвольным VideoUrl и смена URL файлов пользователю недоступны.

    [Authorize]
    [HttpPut("my/{id:guid}")]
    public async Task<IActionResult> UpdateMy(
        Guid id,
        [FromBody] UpdateVideoRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _videoHelper.UpdateMyAsync(userId.Value, id, request, cancellationToken);
        return result.ToActionResult();
    }

    [Authorize]
    [HttpPut("my/{id:guid}/visibility")]
    public async Task<IActionResult> UpdateVisibility(Guid id, UpdateVideoVisibilityRequest request,
        CancellationToken cancellationToken)
    {
        if (User.GetUserId() is not { } userId) return Unauthorized();
        return (await _videoHelper.UpdateVisibilityAsync(userId, id, request, cancellationToken)).ToActionResult();
    }

    [Authorize]
    [HttpDelete("my/{id:guid}")]
    public async Task<IActionResult> DeleteMy(Guid id, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _videoHelper.DeleteMyAsync(userId.Value, id, cancellationToken);
        return result.ToActionResult();
    }
}
