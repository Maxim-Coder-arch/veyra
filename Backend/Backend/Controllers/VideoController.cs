using Backend.Application.Contracts.Videos;
using Backend.Application.Helpers;
using Backend.Controllers.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
[Route("api/videos")]
public class VideoController : ControllerBase
{
    private readonly VideoHelper _videoHelper;

    public VideoController(VideoHelper videoHelper)
    {
        _videoHelper = videoHelper;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await _videoHelper.GetAllAsync(User.GetUserId(), cancellationToken);
        return result.ToActionResult();
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _videoHelper.GetByIdAsync(id, User.GetUserId(), cancellationToken);
        return result.ToActionResult();
    }

    [Authorize]
    [HttpGet("my")]
    public async Task<IActionResult> GetMy(
        [FromQuery] int page,
        [FromQuery] int pageSize,
        [FromQuery] Guid? categoryId,
        [FromQuery] string? sort,
        CancellationToken cancellationToken)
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
            cancellationToken);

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
