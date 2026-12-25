using Backend.Application.Common;
using Backend.Application.Contracts.Channels;
using Backend.Application.Helpers;
using Backend.Controllers.Extensions;
using Backend.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ChannelController : ControllerBase
{
    private readonly ChannelHelper _channelHelper;

    public ChannelController(ChannelHelper channelHelper)
    {
        _channelHelper = channelHelper;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await _channelHelper.GetAllAsync(User.GetUserId(), cancellationToken);
        return result.ToActionResult();
    }

    [HttpGet("catalog")]
    public async Task<IActionResult> GetCatalog(
        CancellationToken cancellationToken,
        [FromQuery] string? search = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 8)
    {
        var result = await _channelHelper.GetCatalogAsync(search, page, pageSize, cancellationToken);
        return result.ToActionResult();
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _channelHelper.GetByIdAsync(id, User.GetUserId(), cancellationToken);
        return result.ToActionResult();
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> GetMe(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _channelHelper.GetMeAsync(userId.Value, cancellationToken);
        return result.ToActionResult();
    }

    [Authorize]
    [HttpPut("me")]
    public async Task<IActionResult> UpdateMe(
        [FromBody] UpdateChannelRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _channelHelper.UpdateMeAsync(userId.Value, request, cancellationToken);
        return result.ToActionResult();
    }

    [Authorize]
    [HttpGet("me/stats")]
    public async Task<IActionResult> GetMeStats(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _channelHelper.GetMeStatsAsync(userId.Value, cancellationToken);
        return result.ToActionResult();
    }

    [Authorize]
    [HttpPost("me/avatar")]
    [RequestSizeLimit(ChannelHelper.MaxAvatarSizeBytes + 64 * 1024)]
    public Task<IActionResult> UploadAvatar(
        [FromForm] IFormFile? file,
        CancellationToken cancellationToken)
    {
        return UploadImageAsync(ChannelImageKind.Avatar, file, cancellationToken);
    }

    [HttpGet("{id:guid}/avatar")]
    public async Task<IActionResult> GetAvatar(Guid id, CancellationToken cancellationToken)
    {
        return await GetImageAsync(id, ChannelImageKind.Avatar, cancellationToken);
    }

    [Authorize]
    [HttpDelete("me/avatar")]
    public async Task<IActionResult> DeleteAvatar(CancellationToken cancellationToken)
    {
        return await DeleteImageAsync(ChannelImageKind.Avatar, cancellationToken);
    }

    [Authorize]
    [HttpPost("me/banner")]
    [RequestSizeLimit(ChannelHelper.MaxBannerSizeBytes + 64 * 1024)]
    public Task<IActionResult> UploadBanner(
        [FromForm] IFormFile? file,
        CancellationToken cancellationToken)
    {
        return UploadImageAsync(ChannelImageKind.Banner, file, cancellationToken);
    }

    [HttpGet("{id:guid}/banner")]
    public async Task<IActionResult> GetBanner(Guid id, CancellationToken cancellationToken)
    {
        return await GetImageAsync(id, ChannelImageKind.Banner, cancellationToken);
    }

    [Authorize]
    [HttpDelete("me/banner")]
    public async Task<IActionResult> DeleteBanner(CancellationToken cancellationToken)
    {
        return await DeleteImageAsync(ChannelImageKind.Banner, cancellationToken);
    }

    private async Task<IActionResult> UploadImageAsync(
        ChannelImageKind kind,
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        if (file == null || file.Length == 0)
        {
            return BadRequest("Файл не выбран");
        }

        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, cancellationToken);

        var result = await _channelHelper.UploadImageAsync(
            userId.Value,
            kind,
            buffer.ToArray(),
            cancellationToken);

        return result.ToActionResult();
    }

    private async Task<IActionResult> GetImageAsync(
        Guid channelId,
        ChannelImageKind kind,
        CancellationToken cancellationToken)
    {
        var result = await _channelHelper.GetImageAsync(channelId, kind, User.GetUserId(), cancellationToken);

        if (!result.IsSuccess || result.Data == null)
        {
            return result.ToActionResult();
        }

        // Запрещаем браузеру «угадывать» тип содержимого и исполнять изображение как HTML/JS.
        Response.Headers.XContentTypeOptions = "nosniff";

        return File(result.Data.Content, result.Data.ContentType);
    }

    private async Task<IActionResult> DeleteImageAsync(
        ChannelImageKind kind,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _channelHelper.DeleteImageAsync(userId.Value, kind, cancellationToken);
        return result.ToActionResult();
    }
}
