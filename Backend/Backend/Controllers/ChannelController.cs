using Backend.Application.Contracts.Channels;
using Backend.Application.Helpers;
using Backend.Controllers.Extensions;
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
        var result = await _channelHelper.GetAllAsync(cancellationToken);
        return result.ToActionResult();
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _channelHelper.GetByIdAsync(id, cancellationToken);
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
}
