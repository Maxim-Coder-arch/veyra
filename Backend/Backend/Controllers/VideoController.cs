using Backend.Application.Common;
using Backend.Application.Contracts.Videos;
using Backend.Application.Helpers;
using Backend.Controllers.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class VideoController : ControllerBase
{
    private readonly VideoHelper _videoHelper;

    public VideoController(VideoHelper videoHelper)
    {
        _videoHelper = videoHelper;
    }

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll()
    {
        OperationResult<List<VideoResponse>> result = await _videoHelper.GetAllAsync();

        return result.ToActionResult();
    }

    [HttpGet("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id)
    {
        OperationResult<VideoResponse> result = await _videoHelper.GetByIdAsync(id);

        return result.ToActionResult();
    }

    [Authorize]
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Create([FromBody] CreateVideoRequest request)
    {
        Guid? userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        OperationResult<VideoResponse> result = await _videoHelper.CreateAsync(request, userId.Value);

        if (result.Status == OperationStatus.Created)
        {
            return CreatedAtAction(nameof(GetById), new { id = result.Data!.Id }, result.Data);
        }

        return result.ToActionResult();
    }
}
