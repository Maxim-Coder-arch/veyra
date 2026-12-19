using Backend.Application.Contracts.Comments;
using Backend.Application.Helpers;
using Backend.Controllers.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[Route("api/videos/{videoId:guid}/comments")]
public class VideoCommentsController : ControllerBase
{
    private readonly CommentHelper _commentHelper;

    public VideoCommentsController(CommentHelper commentHelper)
    {
        _commentHelper = commentHelper;
    }

    [HttpGet]
    public async Task<IActionResult> GetComments(
        Guid videoId,
        [FromQuery] string? sort,
        [FromQuery] int? limit,
        [FromQuery] string? cursor,
        CancellationToken cancellationToken)
    {
        var result = await _commentHelper.GetVideoCommentsAsync(
            videoId,
            User.GetUserId(),
            sort,
            limit,
            cursor,
            cancellationToken);
        return result.ToActionResult();
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> CreateComment(
        Guid videoId,
        [FromBody] CreateVideoCommentRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _commentHelper.CreateRootAsync(videoId, request, userId.Value, cancellationToken);
        return result.ToActionResult();
    }
}
