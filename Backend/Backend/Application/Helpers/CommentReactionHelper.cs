using Backend.Application.Common;
using Backend.Application.Contracts.Comments;
using Backend.Domain.Entities;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Helpers;

public class CommentReactionHelper
{
    private readonly ApplicationDbContext _context;
    private readonly VideoHelper _videoHelper;

    public CommentReactionHelper(ApplicationDbContext context, VideoHelper videoHelper)
    {
        _context = context;
        _videoHelper = videoHelper;
    }

    /// <summary>PUT /api/comments/{commentId}/reaction: установка лайка/дизлайка (upsert).</summary>
    public async Task<OperationResult<CommentReactionResponse>> SetReactionAsync(
        Guid commentId,
        CommentReactionRequest? request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (request?.IsLike is not { } isLike)
        {
            return OperationResult<CommentReactionResponse>.BadRequest("некорректные данные реакции");
        }

        if (!await IsCommentAvailableAsync(commentId, userId, cancellationToken))
        {
            return OperationResult<CommentReactionResponse>.NotFound("Комментарий не найден");
        }

        var existing = await _context.CommentReactions
            .FirstOrDefaultAsync(r => r.UserId == userId && r.CommentId == commentId, cancellationToken);

        if (existing != null)
        {
            existing.IsLike = isLike;
            existing.CreatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);
        }
        else
        {
            _context.CommentReactions.Add(new CommentReaction
            {
                Id = Guid.NewGuid(),
                CommentId = commentId,
                UserId = userId,
                IsLike = isLike,
                CreatedAt = DateTime.UtcNow
            });

            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException)
            {
                // Параллельный запрос успел создать реакцию — уникальный индекс (UserId, CommentId)
                // не даёт дубль; повторяем как обновление.
                _context.ChangeTracker.Clear();

                var concurrent = await _context.CommentReactions
                    .FirstOrDefaultAsync(r => r.UserId == userId && r.CommentId == commentId, cancellationToken);
                if (concurrent == null)
                {
                    return OperationResult<CommentReactionResponse>.Conflict("Не удалось сохранить реакцию");
                }

                concurrent.IsLike = isLike;
                concurrent.CreatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync(cancellationToken);
            }
        }

        var counts = await GetCountsAsync(commentId, cancellationToken);
        return OperationResult<CommentReactionResponse>.Success(new CommentReactionResponse
        {
            CommentId = commentId,
            IsLike = isLike,
            LikesCount = counts.Likes,
            DislikesCount = counts.Dislikes
        });
    }

    /// <summary>DELETE /api/comments/{commentId}/reaction: снятие своей реакции (идемпотентно).</summary>
    public async Task<OperationResult<CommentReactionResponse>> RemoveReactionAsync(
        Guid commentId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (!await IsCommentAvailableAsync(commentId, userId, cancellationToken))
        {
            return OperationResult<CommentReactionResponse>.NotFound("Комментарий не найден");
        }

        var existing = await _context.CommentReactions
            .FirstOrDefaultAsync(r => r.UserId == userId && r.CommentId == commentId, cancellationToken);

        if (existing != null)
        {
            _context.CommentReactions.Remove(existing);
            await _context.SaveChangesAsync(cancellationToken);
        }

        var counts = await GetCountsAsync(commentId, cancellationToken);
        return OperationResult<CommentReactionResponse>.Success(new CommentReactionResponse
        {
            CommentId = commentId,
            IsLike = null,
            LikesCount = counts.Likes,
            DislikesCount = counts.Dislikes
        });
    }

    private async Task<(int Likes, int Dislikes)> GetCountsAsync(Guid commentId, CancellationToken cancellationToken)
    {
        var likes = await _context.CommentReactions
            .AsNoTracking()
            .CountAsync(r => r.CommentId == commentId && r.IsLike, cancellationToken);
        var dislikes = await _context.CommentReactions
            .AsNoTracking()
            .CountAsync(r => r.CommentId == commentId && !r.IsLike, cancellationToken);
        return (likes, dislikes);
    }

    private async Task<bool> IsCommentAvailableAsync(Guid commentId, Guid userId, CancellationToken cancellationToken)
    {
        if (commentId == Guid.Empty)
        {
            return false;
        }

        var comment = await _context.Comments
            .AsNoTracking()
            .Where(c => c.Id == commentId)
            .Select(c => new
            {
                c.VideoId,
                c.AuthorId,
                c.IsDeleted,
                IsHiddenAuthor = c.Author != null &&
                                 c.Author.PrivacySettings != null &&
                                 !c.Author.PrivacySettings.IsProfilePublic
            })
            .FirstOrDefaultAsync(cancellationToken);

        // Реакции запрещены на удалённые и недоступные комментарии (в том числе скрытых авторов).
        if (comment == null ||
            comment.IsDeleted ||
            (comment.IsHiddenAuthor && comment.AuthorId != userId))
        {
            return false;
        }

        return await _videoHelper.AccessibleVideos(userId).AnyAsync(v => v.Id == comment.VideoId, cancellationToken);
    }
}
