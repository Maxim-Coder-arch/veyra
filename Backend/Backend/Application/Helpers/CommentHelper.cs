using System.Globalization;
using System.Linq.Expressions;
using Backend.Application.Common;
using Backend.Application.Contracts.Comments;
using Backend.Application.Notifications;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Helpers;

public class CommentHelper
{
    public const int MaxTextLength = 2000;
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 50;

    private const string SortPopular = "popular";
    private const string SortNew = "new";
    private const string SortOld = "old";

    private readonly ApplicationDbContext _context;
    private readonly VideoHelper _videoHelper;

    private readonly NotificationPublisher _notifications;

    public CommentHelper(ApplicationDbContext context, VideoHelper videoHelper, NotificationPublisher notifications)
    {
        _context = context;
        _videoHelper = videoHelper;
        _notifications = notifications;
    }

    /// <summary>Совместимый общий список комментариев (только к Public + Ready видео, без удалённых).</summary>
    public async Task<OperationResult<List<CommentResponse>>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        // Комментарии авторов со скрытым профилем, комментарии к скрытым видео
        // и к видео, недоступным для публичного просмотра, не показываются.
        var hiddenAuthorIds = _context.User
            .Where(u => u.PrivacySettings != null && !u.PrivacySettings.IsProfilePublic)
            .Select(u => u.Id);
        var hiddenVideoIds = _context.Videos
            .Where(v => hiddenAuthorIds.Contains(v.AuthorId) ||
                        v.Status != VideoStatus.Ready ||
                        v.Visibility != VideoVisibility.Public)
            .Select(v => v.Id);

        var comments = await _context.Comments
            .AsNoTracking()
            .Where(c => !c.IsDeleted && !hiddenAuthorIds.Contains(c.AuthorId) && !hiddenVideoIds.Contains(c.VideoId))
            .OrderBy(c => c.CreatedAt)
            .ThenBy(c => c.Id)
            .Select(BuildProjection(Guid.Empty))
            .ToListAsync(cancellationToken);

        NormalizeAvatars(comments);

        return OperationResult<List<CommentResponse>>.Success(comments);
    }

    /// <summary>Совместимое создание комментария через POST /api/comment (VideoId и ParentCommentId в теле).</summary>
    public async Task<OperationResult<CommentResponse>> CreateAsync(
        CreateCommentRequest request,
        Guid authorId,
        CancellationToken cancellationToken = default)
    {
        if (request == null)
        {
            return OperationResult<CommentResponse>.BadRequest("Некорректные данные комментария");
        }

        if (!await CanAccessVideoAsync(request.VideoId, authorId, cancellationToken))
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
                .Select(c => new { c.VideoId, c.Depth, c.IsDeleted })
                .FirstOrDefaultAsync(cancellationToken);

            // Ответ должен относиться к тому же видео, что и родительский комментарий.
            if (parent == null || parent.VideoId != request.VideoId)
            {
                return OperationResult<CommentResponse>.BadRequest("Родительский комментарий не найден");
            }

            if (parent.IsDeleted)
            {
                return OperationResult<CommentResponse>.BadRequest("Нельзя ответить на удалённый комментарий");
            }

            // Глубина вычисляется по родителю и не принимается от клиента.
            parentCommentId = requestedParentId;
            depth = parent.Depth + 1;
        }

        return await CreateCoreAsync(
            request.VideoId,
            parentCommentId,
            depth,
            request.Text,
            authorId,
            cancellationToken);
    }

    public async Task<OperationResult<CommentResponse>> CreateRootAsync(
        Guid videoId,
        CreateVideoCommentRequest request,
        Guid authorId,
        CancellationToken cancellationToken = default)
    {
        if (request == null)
        {
            return OperationResult<CommentResponse>.BadRequest("Некорректные данные комментария");
        }

        return await CreateCoreAsync(videoId, null, 0, request.Text, authorId, cancellationToken);
    }

    public async Task<OperationResult<CommentResponse>> CreateReplyAsync(
        Guid parentCommentId,
        CreateCommentReplyRequest request,
        Guid authorId,
        CancellationToken cancellationToken = default)
    {
        if (request == null)
        {
            return OperationResult<CommentResponse>.BadRequest("Некорректные данные комментария");
        }

        if (parentCommentId == Guid.Empty)
        {
            return OperationResult<CommentResponse>.BadRequest("Некорректный родительский комментарий");
        }

        var parent = await _context.Comments
            .AsNoTracking()
            .Where(c => c.Id == parentCommentId)
            .Select(c => new
            {
                c.VideoId,
                c.Depth,
                c.AuthorId,
                c.IsDeleted,
                IsHiddenAuthor = c.Author != null &&
                                 c.Author.PrivacySettings != null &&
                                 !c.Author.PrivacySettings.IsProfilePublic
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (parent == null || parent.IsDeleted)
        {
            return OperationResult<CommentResponse>.BadRequest("Родительский комментарий не найден");
        }

        // Недоступное видео и скрытый автор родителя неотличимы от несуществующего родителя.
        if (!await CanAccessVideoAsync(parent.VideoId, authorId, cancellationToken) ||
            (parent.IsHiddenAuthor && parent.AuthorId != authorId))
        {
            return OperationResult<CommentResponse>.BadRequest("Родительский комментарий не найден");
        }

        // Глубина и привязка к видео берутся у непосредственного адресата; клиент их не задаёт.
        return await CreateCoreAsync(
            parent.VideoId,
            parentCommentId,
            parent.Depth + 1,
            request.Text,
            authorId,
            cancellationToken);
    }

    public async Task<OperationResult<CommentPageResponse>> GetVideoCommentsAsync(
        Guid videoId,
        Guid? viewerId,
        string? sort,
        int? limit,
        string? cursor,
        CancellationToken cancellationToken = default)
    {
        if (!await CanAccessVideoAsync(videoId, viewerId, cancellationToken))
        {
            return OperationResult<CommentPageResponse>.NotFound("Видео не найдено");
        }

        var normalizedSort = string.IsNullOrWhiteSpace(sort) ? SortPopular : sort.Trim().ToLowerInvariant();
        if (normalizedSort is not (SortPopular or SortNew or SortOld))
        {
            return OperationResult<CommentPageResponse>.BadRequest(
                "Некорректная сортировка. Допустимые значения: popular, new, old");
        }

        var resolvedLimit = ResolveLimit(limit);
        var currentUserId = viewerId ?? Guid.Empty;

        var query = _context.Comments
            .AsNoTracking()
            .Where(c => c.VideoId == videoId && c.ParentCommentId == null);
        query = ExcludeHiddenAuthors(query, currentUserId);

        var totalCount = await query.CountAsync(c => !c.IsDeleted, cancellationToken);

        List<CommentResponse> rows;

        if (normalizedSort == SortPopular)
        {
            PopularCursor? parsedCursor = null;
            if (!string.IsNullOrWhiteSpace(cursor))
            {
                if (!TryParsePopularCursor(cursor, out var parsed))
                {
                    return OperationResult<CommentPageResponse>.BadRequest("Некорректный курсор");
                }

                parsedCursor = parsed;
            }

            // Вовлечённость = все реакции (лайки + дизлайки) + активные ответы.
            var scored = query.Select(c => new
            {
                Comment = c,
                Score = c.Reactions.Count() + c.Replies.Count(reply => !reply.IsDeleted)
            });

            if (parsedCursor is { } after)
            {
                scored = scored.Where(x =>
                    x.Score < after.Score ||
                    (x.Score == after.Score &&
                     (x.Comment.CreatedAt < after.CreatedAt ||
                      (x.Comment.CreatedAt == after.CreatedAt &&
                       x.Comment.Id.CompareTo(after.CommentId) < 0))));
            }

            rows = await scored
                .OrderByDescending(x => x.Score)
                .ThenByDescending(x => x.Comment.CreatedAt)
                .ThenByDescending(x => x.Comment.Id)
                .Take(resolvedLimit + 1)
                .Select(x => x.Comment)
                .Select(BuildProjection(currentUserId))
                .ToListAsync(cancellationToken);
        }
        else
        {
            var descending = normalizedSort == SortNew;

            if (!string.IsNullOrWhiteSpace(cursor))
            {
                if (!TryParseChronologicalCursor(cursor, out var after))
                {
                    return OperationResult<CommentPageResponse>.BadRequest("Некорректный курсор");
                }

                query = descending
                    ? query.Where(c =>
                        c.CreatedAt < after.CreatedAt ||
                        (c.CreatedAt == after.CreatedAt && c.Id.CompareTo(after.CommentId) < 0))
                    : query.Where(c =>
                        c.CreatedAt > after.CreatedAt ||
                        (c.CreatedAt == after.CreatedAt && c.Id.CompareTo(after.CommentId) > 0));
            }

            var ordered = descending
                ? query.OrderByDescending(c => c.CreatedAt).ThenByDescending(c => c.Id)
                : query.OrderBy(c => c.CreatedAt).ThenBy(c => c.Id);

            rows = await ordered
                .Take(resolvedLimit + 1)
                .Select(BuildProjection(currentUserId))
                .ToListAsync(cancellationToken);
        }

        var hasMore = rows.Count > resolvedLimit;
        if (hasMore)
        {
            rows.RemoveRange(resolvedLimit, rows.Count - resolvedLimit);
        }

        NormalizeAvatars(rows);

        string? nextCursor = null;
        if (hasMore && rows.Count > 0)
        {
            var last = rows[^1];
            nextCursor = normalizedSort == SortPopular
                ? EncodePopularCursor(last.LikesCount + last.DislikesCount + last.RepliesCount, last.CreatedAt, last.Id)
                : EncodeChronologicalCursor(last.CreatedAt, last.Id);
        }

        return OperationResult<CommentPageResponse>.Success(new CommentPageResponse
        {
            Items = rows,
            NextCursor = nextCursor,
            HasMore = hasMore,
            TotalCount = totalCount
        });
    }

    public async Task<OperationResult<CommentPageResponse>> GetRepliesAsync(
        Guid commentId,
        Guid? viewerId,
        int? limit,
        string? cursor,
        CancellationToken cancellationToken = default)
    {
        var parent = await _context.Comments
            .AsNoTracking()
            .Where(c => c.Id == commentId)
            .Select(c => new
            {
                c.VideoId,
                c.AuthorId,
                IsHiddenAuthor = c.Author != null &&
                                 c.Author.PrivacySettings != null &&
                                 !c.Author.PrivacySettings.IsProfilePublic
            })
            .FirstOrDefaultAsync(cancellationToken);

        var currentUserId = viewerId ?? Guid.Empty;

        if (parent == null ||
            !await CanAccessVideoAsync(parent.VideoId, viewerId, cancellationToken) ||
            (parent.IsHiddenAuthor && parent.AuthorId != currentUserId))
        {
            return OperationResult<CommentPageResponse>.NotFound("Комментарий не найден");
        }

        var resolvedLimit = ResolveLimit(limit);

        var query = _context.Comments
            .AsNoTracking()
            .Where(c => c.ParentCommentId == commentId);
        query = ExcludeHiddenAuthors(query, currentUserId);

        var totalCount = await query.CountAsync(c => !c.IsDeleted, cancellationToken);

        if (!string.IsNullOrWhiteSpace(cursor))
        {
            if (!TryParseChronologicalCursor(cursor, out var after))
            {
                return OperationResult<CommentPageResponse>.BadRequest("Некорректный курсор");
            }

            query = query.Where(c =>
                c.CreatedAt > after.CreatedAt ||
                (c.CreatedAt == after.CreatedAt && c.Id.CompareTo(after.CommentId) > 0));
        }

        // Ответы всегда выводятся хронологически (от старых к новым).
        var rows = await query
            .OrderBy(c => c.CreatedAt)
            .ThenBy(c => c.Id)
            .Take(resolvedLimit + 1)
            .Select(BuildProjection(currentUserId))
            .ToListAsync(cancellationToken);

        var hasMore = rows.Count > resolvedLimit;
        if (hasMore)
        {
            rows.RemoveRange(resolvedLimit, rows.Count - resolvedLimit);
        }

        NormalizeAvatars(rows);

        var nextCursor = hasMore && rows.Count > 0
            ? EncodeChronologicalCursor(rows[^1].CreatedAt, rows[^1].Id)
            : null;

        return OperationResult<CommentPageResponse>.Success(new CommentPageResponse
        {
            Items = rows,
            NextCursor = nextCursor,
            HasMore = hasMore,
            TotalCount = totalCount
        });
    }

    public async Task<OperationResult<CommentResponse>> UpdateAsync(
        Guid commentId,
        UpdateCommentRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (request == null)
        {
            return OperationResult<CommentResponse>.BadRequest("Некорректные данные комментария");
        }

        var validation = NormalizeText(request.Text);
        if (validation.Error != null)
        {
            return OperationResult<CommentResponse>.BadRequest(validation.Error);
        }

        var comment = await _context.Comments
            .FirstOrDefaultAsync(c => c.Id == commentId, cancellationToken);

        // Чужой, несуществующий или недоступный комментарий неотличимы друг от друга.
        if (comment == null ||
            comment.AuthorId != userId ||
            !await CanAccessVideoAsync(comment.VideoId, userId, cancellationToken))
        {
            return OperationResult<CommentResponse>.NotFound("Комментарий не найден");
        }

        if (comment.IsDeleted)
        {
            return OperationResult<CommentResponse>.BadRequest("Комментарий удалён");
        }

        comment.Text = validation.Text;
        comment.UpdatedAt = DateTime.UtcNow;
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return OperationResult<CommentResponse>.Conflict("Комментарий изменился. Обновите обсуждение.");
        }

        var response = await LoadResponseAsync(comment.Id, userId, cancellationToken);
        return response == null ? OperationResult<CommentResponse>.NotFound() : OperationResult<CommentResponse>.Success(response);
    }

    public async Task<OperationResult<CommentResponse>> DeleteAsync(
        Guid commentId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var owned = _context.Comments.Where(comment => comment.AuthorId == userId);
        var comment = await owned.FirstOrDefaultAsync(item => item.Id == commentId, cancellationToken);
        if (comment == null || !await CanAccessVideoAsync(comment.VideoId, userId, cancellationToken))
            return OperationResult<CommentResponse>.NotFound("Комментарий не найден");

        var deletion = await SoftDeleteAsync(owned, comment, cancellationToken);
        if (deletion.Status == OperationStatus.Conflict)
            return OperationResult<CommentResponse>.Conflict(deletion.Message!);
        if (!deletion.IsSuccess)
            return OperationResult<CommentResponse>.NotFound(deletion.Message);

        var response = await LoadResponseAsync(comment.Id, userId, cancellationToken);
        return response == null ? OperationResult<CommentResponse>.NotFound() : OperationResult<CommentResponse>.Success(response);
    }

    internal async Task<OperationResult> ModerateDeleteAsync(
        IQueryable<Comment> channelComments, Guid commentId, CancellationToken cancellationToken)
    {
        var comment = await channelComments.FirstOrDefaultAsync(item => item.Id == commentId, cancellationToken);
        return comment == null ? OperationResult.NotFound("Комментарий не найден") :
            await SoftDeleteAsync(channelComments, comment, cancellationToken);
    }

    private async Task<OperationResult> SoftDeleteAsync(
        IQueryable<Comment> allowed, Comment comment, CancellationToken cancellationToken)
    {
        if (comment.IsDeleted) return OperationResult.Success();

        comment.IsDeleted = true;
        comment.Text = string.Empty;
        comment.UpdatedAt = DateTime.UtcNow;
        var reactions = await _context.CommentReactions.Where(item => item.CommentId == comment.Id).ToListAsync(cancellationToken);
        _context.CommentReactions.RemoveRange(reactions);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            return OperationResult.Success();
        }
        catch (DbUpdateConcurrencyException)
        {
            var current = await allowed.AsNoTracking().Where(item => item.Id == comment.Id)
                .Select(item => (bool?)item.IsDeleted).SingleOrDefaultAsync(cancellationToken);
            return current switch
            {
                true => OperationResult.Success(),
                false => OperationResult.Conflict("Комментарий изменился. Обновите обсуждение."),
                _ => OperationResult.NotFound("Комментарий не найден")
            };
        }
    }

    private async Task<OperationResult<CommentResponse>> CreateCoreAsync(
        Guid videoId,
        Guid? parentCommentId,
        int depth,
        string? text,
        Guid authorId,
        CancellationToken cancellationToken)
    {
        var validation = NormalizeText(text);
        if (validation.Error != null)
        {
            return OperationResult<CommentResponse>.BadRequest(validation.Error);
        }

        if (!await CanAccessVideoAsync(videoId, authorId, cancellationToken))
        {
            return OperationResult<CommentResponse>.NotFound("Видео не найдено");
        }

        var comment = new Comment
        {
            Id = Guid.NewGuid(),
            AuthorId = authorId,
            VideoId = videoId,
            ParentCommentId = parentCommentId,
            Depth = depth,
            Text = validation.Text,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = null
        };

        _context.Comments.Add(comment);
        await _notifications.CommentPostedAsync(comment, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        var response = await LoadResponseAsync(comment.Id, authorId, cancellationToken);
        return OperationResult<CommentResponse>.Success(response!);
    }

    private async Task<CommentResponse?> LoadResponseAsync(
        Guid commentId,
        Guid currentUserId,
        CancellationToken cancellationToken)
    {
        var response = await _context.Comments
            .AsNoTracking()
            .Where(c => c.Id == commentId)
            .Select(BuildProjection(currentUserId))
            .FirstOrDefaultAsync(cancellationToken);

        if (response != null)
        {
            response.AuthorAvatarUrl = UserProfileHelper.NormalizeAvatarUrl(response.AuthorId, response.AuthorAvatarUrl);
        }

        return response;
    }

    private Task<bool> CanAccessVideoAsync(Guid videoId, Guid? viewerId, CancellationToken cancellationToken)
    {
        if (videoId == Guid.Empty)
        {
            return Task.FromResult(false);
        }

        return _videoHelper.AccessibleVideos(viewerId).AnyAsync(v => v.Id == videoId, cancellationToken);
    }

    private IQueryable<Comment> ExcludeHiddenAuthors(IQueryable<Comment> query, Guid currentUserId)
    {
        var hiddenAuthorIds = _context.User
            .Where(u => u.PrivacySettings != null && !u.PrivacySettings.IsProfilePublic)
            .Select(u => u.Id);

        return query.Where(c => !hiddenAuthorIds.Contains(c.AuthorId) || c.AuthorId == currentUserId);
    }

    private static int ResolveLimit(int? limit)
    {
        if (limit is null or < 1)
        {
            return DefaultPageSize;
        }

        return Math.Min(limit.Value, MaxPageSize);
    }

    private static (string? Error, string Text) NormalizeText(string? text)
    {
        var normalized = text?.Trim() ?? string.Empty;

        if (normalized.Length == 0)
        {
            return ("Текст комментария обязателен", string.Empty);
        }

        if (normalized.Length > MaxTextLength)
        {
            return ($"Текст комментария должен содержать не более {MaxTextLength} символов", string.Empty);
        }

        return (null, normalized);
    }

    private static void NormalizeAvatars(IEnumerable<CommentResponse> comments)
    {
        foreach (var comment in comments)
        {
            comment.AuthorAvatarUrl = UserProfileHelper.NormalizeAvatarUrl(comment.AuthorId, comment.AuthorAvatarUrl);
        }
    }

    private static string EncodeChronologicalCursor(DateTime createdAt, Guid commentId)
    {
        var utc = DateTime.SpecifyKind(createdAt, DateTimeKind.Utc);
        return CursorCodec.Encode(utc.Ticks.ToString(CultureInfo.InvariantCulture), commentId.ToString("N"));
    }

    private static bool TryParseChronologicalCursor(string cursor, out ChronologicalCursor parsed)
    {
        parsed = default;
        if (!CursorCodec.TryDecode(cursor, 2, out var parts))
        {
            return false;
        }

        if (!TryParseTicks(parts[0], out var createdAt) || !Guid.TryParseExact(parts[1], "N", out var commentId))
        {
            return false;
        }

        parsed = new ChronologicalCursor(createdAt, commentId);
        return true;
    }

    private static string EncodePopularCursor(int score, DateTime createdAt, Guid commentId)
    {
        var utc = DateTime.SpecifyKind(createdAt, DateTimeKind.Utc);
        return CursorCodec.Encode(
            score.ToString(CultureInfo.InvariantCulture),
            utc.Ticks.ToString(CultureInfo.InvariantCulture),
            commentId.ToString("N"));
    }

    private static bool TryParsePopularCursor(string cursor, out PopularCursor parsed)
    {
        parsed = default;
        if (!CursorCodec.TryDecode(cursor, 3, out var parts))
        {
            return false;
        }

        if (!int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var score) ||
            !TryParseTicks(parts[1], out var createdAt) ||
            !Guid.TryParseExact(parts[2], "N", out var commentId))
        {
            return false;
        }

        parsed = new PopularCursor(score, createdAt, commentId);
        return true;
    }

    private static bool TryParseTicks(string value, out DateTime result)
    {
        result = default;
        if (!long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var ticks) ||
            ticks < DateTime.MinValue.Ticks ||
            ticks > DateTime.MaxValue.Ticks)
        {
            return false;
        }

        result = new DateTime(ticks, DateTimeKind.Utc);
        return true;
    }

    private static Expression<Func<Comment, CommentResponse>> BuildProjection(Guid currentUserId) => comment =>
        new CommentResponse
        {
            Id = comment.Id,
            VideoId = comment.VideoId,
            ParentCommentId = comment.ParentCommentId,
            Depth = comment.Depth,
            Text = comment.IsDeleted ? string.Empty : comment.Text,
            IsDeleted = comment.IsDeleted,
            AuthorId = comment.AuthorId,
            AuthorName = comment.Author != null ? comment.Author.DisplayName : string.Empty,
            AuthorChannelId = !comment.IsDeleted && comment.Author != null && comment.Author.Channel != null &&
                (comment.AuthorId == currentUserId || comment.Author.PrivacySettings == null ||
                 comment.Author.PrivacySettings.IsProfilePublic)
                ? (Guid?)comment.Author.Channel.Id : null,
            AuthorChannelName = comment.Author != null && comment.Author.Channel != null
                ? comment.Author.Channel.Name
                : string.Empty,
            AuthorAvatarUrl = comment.Author != null ? comment.Author.AvatarUrl : null,
            IsVideoAuthor = comment.Video != null && comment.Video.AuthorId == comment.AuthorId,
            CreatedAt = comment.CreatedAt,
            UpdatedAt = comment.UpdatedAt,
            // Ответы авторов со скрытым профилем не раскрываются другим пользователям.
            RepliesCount = comment.Replies.Count(reply =>
                !reply.IsDeleted &&
                (reply.Author == null ||
                 reply.Author.PrivacySettings == null ||
                 reply.Author.PrivacySettings.IsProfilePublic ||
                 reply.AuthorId == currentUserId)),
            LikesCount = comment.Reactions.Count(reaction => reaction.IsLike),
            DislikesCount = comment.Reactions.Count(reaction => !reaction.IsLike),
            CurrentUserReaction = comment.Reactions
                .Where(reaction => reaction.UserId == currentUserId)
                .Select(reaction => (bool?)reaction.IsLike)
                .FirstOrDefault()
        };

    private readonly record struct ChronologicalCursor(DateTime CreatedAt, Guid CommentId);

    private readonly record struct PopularCursor(int Score, DateTime CreatedAt, Guid CommentId);
}
