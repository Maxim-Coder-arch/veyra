using Backend.Application.Common;
using Backend.Application.Contracts.Comments;
using Backend.Domain.Entities;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Helpers;

public class CommentHelper
{
    private readonly ApplicationDbContext _context;

    public CommentHelper(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<OperationResult<List<CommentResponse>>> GetAllAsync()
    {
        // Комментарии авторов со скрытым профилем и комментарии к скрытым видео не показываются.
        var hiddenAuthorIds = _context.User
            .Where(u => u.PrivacySettings != null && !u.PrivacySettings.IsProfilePublic)
            .Select(u => u.Id);
        var hiddenVideoIds = _context.Videos
            .Where(v => hiddenAuthorIds.Contains(v.AuthorId))
            .Select(v => v.Id);

        var comments = await _context.Comments
            .AsNoTracking()
            .Where(c => !hiddenAuthorIds.Contains(c.AuthorId) && !hiddenVideoIds.Contains(c.VideoId))
            .ToListAsync();

        return OperationResult<List<CommentResponse>>.Success(
            comments.Select(ToResponse).ToList());
    }

    public async Task<OperationResult<CommentResponse>> CreateAsync(CreateCommentRequest request, Guid authorId)
    {
        var videoExists = await _context.Videos
            .AsNoTracking()
            .AnyAsync(v => v.Id == request.VideoId);

        if (!videoExists)
        {
            return OperationResult<CommentResponse>.NotFound("Видео не найдено");
        }

        Guid? parentCommentId = null;
        var depth = 0;

        if (request.ParentCommentId is { } requestedParentId)
        {
            if (requestedParentId == Guid.Empty)
            {
                return OperationResult<CommentResponse>.BadRequest("Некорректный родительский комментарий");
            }

            var parent = await _context.Comments
                .AsNoTracking()
                .Where(c => c.Id == requestedParentId)
                .Select(c => new { c.VideoId, c.Depth })
                .FirstOrDefaultAsync();

            // Ответ должен относиться к тому же видео, что и родительский комментарий.
            if (parent == null || parent.VideoId != request.VideoId)
            {
                return OperationResult<CommentResponse>.BadRequest("Родительский комментарий не найден");
            }

            if (parent.Depth >= Comment.MaxDepth)
            {
                return OperationResult<CommentResponse>.BadRequest(
                    $"Достигнута максимальная глубина ответов ({Comment.MaxDepth})");
            }

            // Глубина вычисляется по родителю и не принимается от клиента.
            parentCommentId = requestedParentId;
            depth = parent.Depth + 1;
        }

        var comment = new Comment
        {
            Id = Guid.NewGuid(),
            AuthorId = authorId,
            VideoId = request.VideoId,
            ParentCommentId = parentCommentId,
            Depth = depth,
            Text = request.Text,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = null
        };

        _context.Comments.Add(comment);
        await _context.SaveChangesAsync();

        return OperationResult<CommentResponse>.Success(ToResponse(comment));
    }

    private static CommentResponse ToResponse(Comment comment)
    {
        return new CommentResponse
        {
            Id = comment.Id,
            AuthorId = comment.AuthorId,
            VideoId = comment.VideoId,
            ParentCommentId = comment.ParentCommentId,
            Depth = comment.Depth,
            Text = comment.Text,
            CreatedAt = comment.CreatedAt,
            UpdatedAt = comment.UpdatedAt
        };
    }
}
