using Backend.Application.Common;
using Backend.Application.Contracts.Videos;
using Backend.Application.Helpers;
using Backend.Controllers.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[Route("api/videos/uploads")]
public class VideoUploadController : ControllerBase
{
    private readonly VideoUploadHelper _uploadHelper;

    public VideoUploadController(VideoUploadHelper uploadHelper)
    {
        _uploadHelper = uploadHelper;
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateVideoUploadRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _uploadHelper.CreateAsync(request, userId.Value, cancellationToken);

        if (result.Status == OperationStatus.Created)
        {
            return CreatedAtAction(nameof(GetById), new { id = result.Data!.Id }, result.Data);
        }

        return result.ToActionResult();
    }

    [Authorize]
    [HttpGet("my")]
    public async Task<IActionResult> GetMy(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _uploadHelper.GetMyAsync(userId.Value, cancellationToken);
        return result.ToActionResult();
    }

    [Authorize]
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _uploadHelper.GetStateAsync(id, userId.Value, cancellationToken);
        return result.ToActionResult();
    }

    [Authorize]
    [HttpPost("{id:guid}/parts/urls")]
    public async Task<IActionResult> RequestPartUrls(
        Guid id,
        [FromBody] RequestVideoUploadPartUrlsRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _uploadHelper.RequestPartUrlsAsync(id, userId.Value, request, cancellationToken);
        return result.ToActionResult();
    }

    [Authorize]
    [HttpPost("{id:guid}/complete")]
    public async Task<IActionResult> Complete(Guid id, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _uploadHelper.CompleteAsync(id, userId.Value, cancellationToken);
        return result.ToActionResult();
    }

    [Authorize]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _uploadHelper.CancelAsync(id, userId.Value, cancellationToken);
        return result.ToActionResult();
    }
}
