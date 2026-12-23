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

    [AllowAnonymous]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [HttpGet("/api/users/{userId:guid}/library/history")]
    public async Task<IActionResult> GetPublicHistory(
        Guid userId, [FromQuery] int? limit, [FromQuery] string? cursor, CancellationToken cancellationToken)
    {
        var result = await _libraryHelper.GetHistoryAsync(userId, User.GetUserId(), limit, cursor, cancellationToken);
        return result is { IsSuccess: true, Data: { } page }
            ? Ok(new { Items = page.Items.Select(item => new { item.Video, item.LastViewedAt }), page.HasMore, page.NextCursor })
            : result.ToActionResult();
    }

    [AllowAnonymous]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [HttpGet("/api/users/{userId:guid}/library/liked")]
    public async Task<IActionResult> GetPublicLiked(
        Guid userId, [FromQuery] int? limit, [FromQuery] string? cursor, CancellationToken cancellationToken)
    {
        var result = await _libraryHelper.GetLikedAsync(userId, User.GetUserId(), limit, cursor, cancellationToken);
        return result.ToActionResult();
    }

    [AllowAnonymous]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [HttpGet("/api/users/{userId:guid}/library/subscriptions")]
    public async Task<IActionResult> GetPublicSubscriptions(
        Guid userId, [FromQuery] int? limit, [FromQuery] string? cursor, CancellationToken cancellationToken)
    {
        var result = await _libraryHelper.GetSubscriptionsAsync(userId, User.GetUserId(), limit, cursor, cancellationToken);
        return result.ToActionResult();
    }
}
