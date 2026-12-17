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
    public IActionResult GetAll()
    {
        var result = _videoReactionHelper.GetAll();
        return result.ToActionResult();
    }

    [HttpGet("{id:guid}")]
    public IActionResult GetById(Guid id)
    {
        var result = _videoReactionHelper.GetById(id);
        return result.ToActionResult();
    }

    [HttpGet("video/{videoId:guid}")]
    public IActionResult GetByVideoId(Guid videoId)
    {
        var result = _videoReactionHelper.GetByVideoId(videoId);
        return result.ToActionResult();
    }

    [Authorize]
    [HttpPost]
    public IActionResult Create([FromBody] CreateVideoReactionRequest request)
    {
        var userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = _videoReactionHelper.Create(request, userId.Value);

        if (result.Status == OperationStatus.Created)
        {
            return CreatedAtAction(nameof(GetById), new { id = result.Data!.Id }, result.Data);
        }

        return result.ToActionResult();
    }

    [Authorize]
    [HttpPut("{id:guid}")]
    public IActionResult Update(Guid id, [FromBody] UpdateVideoReactionRequest request)
    {
        var userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = _videoReactionHelper.Update(id, request, userId.Value);
        return result.ToActionResult();
    }

    [Authorize]
    [HttpDelete("{id:guid}")]
    public IActionResult Delete(Guid id)
    {
        var userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = _videoReactionHelper.Delete(id, userId.Value);
        return result.ToActionResult();
    }
}