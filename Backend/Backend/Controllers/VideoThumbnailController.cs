using Backend.Application.Helpers;
using Backend.Controllers.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[Route("api/videos")]
public class VideoThumbnailController(VideoThumbnailHelper thumbnails) : ControllerBase
{
    [HttpGet("{id:guid}/thumbnail")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "private, no-store";
        var result = await thumbnails.GetAsync(id, User.GetUserId(), cancellationToken);
        if (!result.IsSuccess || result.Data == null) return result.ToActionResult();

        Response.Headers.XContentTypeOptions = "nosniff";
        return File(result.Data.Content, result.Data.ContentType!);
    }

    [Authorize]
    [HttpPost("my/{id:guid}/thumbnail")]
    [RequestSizeLimit(VideoThumbnailHelper.MaxSizeBytes + 64 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = VideoThumbnailHelper.MaxSizeBytes + 64 * 1024)]
    public async Task<IActionResult> Save(Guid id, [FromForm] IFormFile? file, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId == null) return Unauthorized();
        if (file == null || file.Length == 0 || file.Length > VideoThumbnailHelper.MaxSizeBytes)
            return BadRequest("Выберите изображение размером до 3 МБ");

        await using var stream = new MemoryStream((int)file.Length);
        await file.CopyToAsync(stream, cancellationToken);
        return (await thumbnails.SaveAsync(id, userId.Value, stream.ToArray(), cancellationToken)).ToActionResult();
    }

    [Authorize]
    [HttpDelete("my/{id:guid}/thumbnail")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId == null) return Unauthorized();
        return (await thumbnails.DeleteAsync(id, userId.Value, cancellationToken)).ToActionResult();
    }
}
