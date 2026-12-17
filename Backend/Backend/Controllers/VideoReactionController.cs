using Backend.Application.Common;
using Backend.Application.Contracts.VideoReactions;
using Backend.Application.Helpers;
using Backend.Controllers.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class VideoReactionController : ControllerBase
{
    private readonly VideoReactionHelper _videoReactionHelper;

    public VideoReactionController(VideoReactionHelper videoReactionHelper)
    {
        _videoReactionHelper = videoReactionHelper;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await _videoReactionHelper.GetAllAsync(cancellationToken);
        return result.ToActionResult();
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _videoReactionHelper.GetByIdAsync(id, cancellationToken);
        return result.ToActionResult();
    }

    [HttpGet("video/{videoId:guid}")]
    public async Task<IActionResult> GetByVideoId(Guid videoId, CancellationToken cancellationToken)
    {
        var result = await _videoReactionHelper.GetByVideoIdAsync(videoId, cancellationToken);
        return result.ToActionResult();
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateVideoReactionRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _videoReactionHelper.CreateAsync(request, userId.Value, cancellationToken);

        if (result.Status == OperationStatus.Created)
        {
            return CreatedAtAction(nameof(GetById), new { id = result.Data!.Id }, result.Data);
        }

        return result.ToActionResult();
    }

    [Authorize]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateVideoReactionRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _videoReactionHelper.UpdateAsync(id, request, userId.Value, cancellationToken);
        return result.ToActionResult();
    }

    [Authorize]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _videoReactionHelper.DeleteAsync(id, userId.Value, cancellationToken);
        return result.ToActionResult();
    }
}
