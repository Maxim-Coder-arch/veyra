using Backend.Application.Common;
using Backend.Application.Contracts.Comments;
using Backend.Application.Helpers;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Studio;

public sealed class StudioDiscussionService(StudioCommentsService studio, CommentHelper comments)
{
    public async Task<OperationResult<CommentPageResponse>> ReadRepliesAsync(
        Guid ownerId, Guid id, int? limit, string? cursor, CancellationToken token)
    {
        var allowed = await studio.ForOwnerAsync(ownerId, token);
        if (!await allowed.AnyAsync(item => item.Id == id, token))
            return OperationResult<CommentPageResponse>.NotFound("Комментарий не найден");

        return await comments.GetRepliesAsync(id, ownerId, limit, cursor, token);
    }

    public async Task<OperationResult<CommentResponse>> ReplyAsync(
        Guid ownerId, Guid id, CreateCommentReplyRequest request, CancellationToken token)
    {
        var allowed = await studio.ForOwnerAsync(ownerId, token);
        if (!await allowed.AnyAsync(item => item.Id == id && !item.IsDeleted, token))
            return OperationResult<CommentResponse>.NotFound("Комментарий не найден");

        return await comments.CreateReplyAsync(id, request, ownerId, token);
    }

    public async Task<OperationResult> DeleteAsync(Guid ownerId, Guid id, CancellationToken token)
    {
        var allowed = await studio.ForOwnerAsync(ownerId, token);
        return await comments.ModerateDeleteAsync(allowed, id, token);
    }
}
