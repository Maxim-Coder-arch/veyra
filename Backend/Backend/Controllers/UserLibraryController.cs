using Backend.Application.Helpers;
using Backend.Controllers.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

/// <summary>Раздел «Ваша библиотека»: данные доступны только владельцу и только по JWT.</summary>
[ApiController]
[Authorize]
[Route("api/users/me/library")]
public class UserLibraryController : ControllerBase
{
    private readonly UserLibraryHelper _libraryHelper;

    public UserLibraryController(UserLibraryHelper libraryHelper)
    {
        _libraryHelper = libraryHelper;
    }

    [HttpGet("history")]
    public async Task<IActionResult> GetHistory(
        [FromQuery] int? limit,
        [FromQuery] string? cursor,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _libraryHelper.GetHistoryAsync(userId.Value, limit, cursor, cancellationToken);
        return result.ToActionResult();
    }

    [HttpGet("liked")]
    public async Task<IActionResult> GetLiked(
        [FromQuery] int? limit,
        [FromQuery] string? cursor,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _libraryHelper.GetLikedAsync(userId.Value, limit, cursor, cancellationToken);
        return result.ToActionResult();
    }

    [HttpGet("subscriptions")]
    public async Task<IActionResult> GetSubscriptions(
        [FromQuery] int? limit,
        [FromQuery] string? cursor,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _libraryHelper.GetSubscriptionsAsync(userId.Value, limit, cursor, cancellationToken);
        return result.ToActionResult();
    }

    [HttpGet("commented")]
    public async Task<IActionResult> GetCommented(
        [FromQuery] int? limit,
        [FromQuery] string? cursor,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _libraryHelper.GetCommentedAsync(userId.Value, limit, cursor, cancellationToken);
        return result.ToActionResult();
    }
}
