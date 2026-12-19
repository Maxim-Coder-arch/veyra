using Backend.Application.Contracts.Comments;
using Backend.Application.Helpers;
using Backend.Controllers.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[Route("api/comments")]
public class CommentsController : ControllerBase
{
    private readonly CommentHelper _commentHelper;
    private readonly CommentReactionHelper _commentReactionHelper;

    public CommentsController(CommentHelper commentHelper, CommentReactionHelper commentReactionHelper)
    {
        _commentHelper = commentHelper;
        _commentReactionHelper = commentReactionHelper;
    }

    [HttpGet("{commentId:guid}/replies")]
    public async Task<IActionResult> GetReplies(
        Guid commentId,
        [FromQuery] int? limit,
        [FromQuery] string? cursor,
        CancellationToken cancellationToken)
    {
        var result = await _commentHelper.GetRepliesAsync(
            commentId,
            User.GetUserId(),
            limit,
            cursor,
            cancellationToken);
        return result.ToActionResult();
    }

    [Authorize]
    [HttpPost("{commentId:guid}/replies")]
    public async Task<IActionResult> CreateReply(
        Guid commentId,
        [FromBody] CreateCommentReplyRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _commentHelper.CreateReplyAsync(commentId, request, userId.Value, cancellationToken);
        return result.ToActionResult();
    }

    [Authorize]
    [HttpPut("{commentId:guid}")]
    public async Task<IActionResult> Update(
        Guid commentId,
        [FromBody] UpdateCommentRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _commentHelper.UpdateAsync(commentId, request, userId.Value, cancellationToken);
        return result.ToActionResult();
    }

    [Authorize]
    [HttpDelete("{commentId:guid}")]
    public async Task<IActionResult> Delete(Guid commentId, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _commentHelper.DeleteAsync(commentId, userId.Value, cancellationToken);
        return result.ToActionResult();
    }

    [Authorize]
    [HttpPut("{commentId:guid}/reaction")]
    public async Task<IActionResult> SetReaction(
        Guid commentId,
        [FromBody] CommentReactionRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _commentReactionHelper.SetReactionAsync(
            commentId,
            request,
            userId.Value,
            cancellationToken);
        return result.ToActionResult();
    }

    [Authorize]
    [HttpDelete("{commentId:guid}/reaction")]
    public async Task<IActionResult> RemoveReaction(Guid commentId, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _commentReactionHelper.RemoveReactionAsync(commentId, userId.Value, cancellationToken);
        return result.ToActionResult();
    }
}
