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
    public async Task<IActionResult> GetAll()
    {
        var result = await _videoHelper.GetAllAsync();
        return result.ToActionResult();
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var result = await _videoHelper.GetByIdAsync(id);
        return result.ToActionResult();
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateVideoRequest request)
    {
        var userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _videoHelper.CreateAsync(request, userId.Value);

        if (result.Status == OperationStatus.Created)
        {
            return CreatedAtAction(nameof(GetById), new { id = result.Data!.Id }, result.Data);
        }

        return result.ToActionResult();
    }
}
