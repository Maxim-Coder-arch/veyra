using Backend.Application.Helpers;
using Backend.Controllers.Extensions;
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
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll()
    {
        Application.Common.OperationResult<List<Application.Contracts.Channels.ChannelResponse>> result = await _channelHelper.GetAllAsync();

        return result.ToActionResult();
    }

    [HttpGet("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id)
    {
        Application.Common.OperationResult<Application.Contracts.Channels.ChannelResponse> result = await _channelHelper.GetByIdAsync(id);

        return result.ToActionResult();
    }
}
