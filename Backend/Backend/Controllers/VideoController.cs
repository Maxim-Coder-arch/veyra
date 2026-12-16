using Backend.Application.Common;
using Backend.Application.Helpers;
using Backend.Controllers.Extensions;
using Backend.Domain.Entities;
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

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] Video video)
    {
        var result = await _videoHelper.CreateAsync(video);

        if (result.Status == OperationStatus.Created)
        {
            return CreatedAtAction(nameof(GetAll), new { id = result.Data!.Id }, result.Data);
        }

        return result.ToActionResult();
    }
}
