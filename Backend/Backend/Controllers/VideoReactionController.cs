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
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetAll()
    {
        Application.Common.OperationResult<List<VideoReaction>> result = _videoReactionHelper.GetAll();

        return result.ToActionResult();
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult GetById(Guid id)
    {
        Application.Common.OperationResult<VideoReaction> result = _videoReactionHelper.GetById(id);

        return result.ToActionResult();
    }

    [HttpGet("video/{videoId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetByVideoId(Guid videoId)
    {
        Application.Common.OperationResult<List<VideoReaction>> result = _videoReactionHelper.GetByVideoId(videoId);

        return result.ToActionResult();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public IActionResult Create([FromBody] VideoReaction reaction)
    {
        Application.Common.OperationResult<VideoReaction> result = _videoReactionHelper.Create(reaction);

        return result.ToActionResult();
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult Update(Guid id, [FromBody] VideoReaction updatedReaction)
    {
        Application.Common.OperationResult<VideoReaction> result = _videoReactionHelper.Update(id, updatedReaction);

        return result.ToActionResult();
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult Delete(Guid id)
    {
        Application.Common.OperationResult result = _videoReactionHelper.Delete(id);

        return result.ToActionResult();
    }
}
