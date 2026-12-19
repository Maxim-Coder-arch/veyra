using Backend.Application.Helpers;
using Backend.Controllers.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[Route("api/channels/{channelId:guid}/subscription")]
public class ChannelSubscriptionController : ControllerBase
{
    private readonly ChannelSubscriptionHelper _subscriptionHelper;

    public ChannelSubscriptionController(ChannelSubscriptionHelper subscriptionHelper)
    {
        _subscriptionHelper = subscriptionHelper;
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Subscribe(Guid channelId, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _subscriptionHelper.SubscribeAsync(channelId, userId.Value, cancellationToken);
        return result.ToActionResult();
    }

    [Authorize]
    [HttpDelete]
    public async Task<IActionResult> Unsubscribe(Guid channelId, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _subscriptionHelper.UnsubscribeAsync(channelId, userId.Value, cancellationToken);
        return result.ToActionResult();
    }
}
