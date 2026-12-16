using Backend.Application.Helpers;
using Backend.Controllers.Extensions;
using Backend.Domain.Entities;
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

    [HttpPost]
    public IActionResult Create([FromBody] VideoReaction reaction)
    {
        var result = _videoReactionHelper.Create(reaction);
        return result.ToActionResult();
    }

    [HttpPut("{id:guid}")]
    public IActionResult Update(Guid id, [FromBody] VideoReaction updatedReaction)
    {
        var result = _videoReactionHelper.Update(id, updatedReaction);
        return result.ToActionResult();
    }

    [HttpDelete("{id:guid}")]
    public IActionResult Delete(Guid id)
    {
        var result = _videoReactionHelper.Delete(id);
        return result.ToActionResult();
    }
}
