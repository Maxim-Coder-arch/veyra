using System.Linq.Expressions;
using Backend.Application.Common;
using Backend.Application.Contracts.Common;
using Backend.Application.Contracts.Videos;
using Backend.Application.Notifications;
using Backend.Application.Studio;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Helpers;

public class VideoHelper
{
    public const int MaxTitleLength = 200;
    public const int MaxDescriptionLength = 5000;
    public const int MaxUrlLength = 2000;
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    private readonly ApplicationDbContext _context;

    private readonly NotificationPublisher _notifications;

    public VideoHelper(ApplicationDbContext context, NotificationPublisher notifications)
    {
        _context = context;
        _notifications = notifications;
    }

    public async Task<OperationResult<VideoResponse>> GetByIdAsync(
        Guid id,
        Guid? viewerId = null,
        CancellationToken cancellationToken = default)
    {
        var video = await AccessibleVideos(viewerId)
            .Where(video => video.Id == id)
            .Select(ResponseProjection)
            .FirstOrDefaultAsync(cancellationToken);

        return video == null
            ? OperationResult<VideoResponse>.NotFound()
            : OperationResult<VideoResponse>.Success(video);
    }

    /// <summary>Проверяет доступ к видео и связанным публичным медиа.</summary>
    internal IQueryable<Video> AccessibleVideos(Guid? viewerId)
    {
        var hiddenAuthors = GetHiddenAuthorIds();
        return _context.Videos.AsNoTracking().Where(video =>
            video.AuthorId == viewerId ||
            (video.Status == VideoStatus.Ready &&
             (video.Visibility == VideoVisibility.Public || video.Visibility == VideoVisibility.Unlisted) &&
             !hiddenAuthors.Contains(video.AuthorId)));
    }

    public static bool CanAccess(VideoStatus status, VideoVisibility visibility, bool isOwner) =>
        isOwner || (status == VideoStatus.Ready && visibility is VideoVisibility.Public or VideoVisibility.Unlisted);

    private IQueryable<Guid> GetHiddenAuthorIds() =>
        _context.User
            .Where(u => u.PrivacySettings != null && !u.PrivacySettings.IsProfilePublic)
            .Select(u => u.Id);

    public async Task<OperationResult<PagedResult<VideoResponse>>> GetMyAsync(
        Guid userId,
        int page,
        int pageSize,
        Guid? categoryId,
        string? sort,
        CancellationToken cancellationToken = default,
        string? status = null)
    {
        if (page < 1)
        {
            page = 1;
        }

        if (pageSize < 1)
        {
            pageSize = DefaultPageSize;
        }
        else if (pageSize > MaxPageSize)
        {
            pageSize = MaxPageSize;
        }

        if (categoryId == Guid.Empty)
        {
            return OperationResult<PagedResult<VideoResponse>>.BadRequest("Некорректный идентификатор категории");
        }

        var sortOrder = sort?.Trim().ToLowerInvariant();
        var descending = sortOrder switch
        {
            null or "" or "date_desc" or "desc" => true,
            "date_asc" or "asc" => false,
            _ => (bool?)null
        };

        if (descending == null)
        {
            return OperationResult<PagedResult<VideoResponse>>.BadRequest(
                "Некорректный параметр сортировки. Допустимые значения: date_desc, date_asc");
        }

        var query = _context.Videos
            .AsNoTracking()
            .Where(v => v.AuthorId == userId);

        if (categoryId is { } filterCategoryId)
        {
            query = query.Where(v => v.CategoryId == filterCategoryId);
        }

        if (!StudioContentFilter.IsValid(status))
        {
            return OperationResult<PagedResult<VideoResponse>>.BadRequest("Некорректный фильтр состояния");
        }

        query = StudioContentFilter.Apply(query, status);

        var totalCount = await query.CountAsync(cancellationToken);

        var ordered = descending.Value
            ? query.OrderByDescending(v => v.CreatedAt).ThenByDescending(v => v.Id)
            : query.OrderBy(v => v.CreatedAt).ThenBy(v => v.Id);

        var items = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(ResponseProjection)
            .ToListAsync(cancellationToken);

        return OperationResult<PagedResult<VideoResponse>>.Success(new PagedResult<VideoResponse>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize)
        });
    }

    public async Task<OperationResult<VideoResponse>> GetMyByIdAsync(
        Guid userId,
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var video = await _context.Videos
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == id && v.AuthorId == userId, cancellationToken);

        if (video == null)
        {
            return OperationResult<VideoResponse>.NotFound();
        }

        return OperationResult<VideoResponse>.Success(ToResponse(video));
    }

    public async Task<OperationResult<VideoResponse>> UpdateMyAsync(
        Guid userId,
        Guid id,
        UpdateVideoRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.Visibility is { } visibility && !Enum.IsDefined(visibility))
        {
            return OperationResult<VideoResponse>.BadRequest("Недопустимая видимость видео");
        }

        var validation = ValidateVideoFields(
            request.Title,
            request.Description,
            request.ThumbnailUrl,
            request.CategoryId);

        if (validation.Error != null)
        {
            return OperationResult<VideoResponse>.BadRequest(validation.Error);
        }

        var video = await _context.Videos
            .FirstOrDefaultAsync(v => v.Id == id && v.AuthorId == userId, cancellationToken);

        // Чужое видео не отличаем от несуществующего, чтобы не раскрывать его наличие.
        if (video == null)
        {
            return OperationResult<VideoResponse>.NotFound();
        }

        var categoryError = await CheckCategoryAsync(request.CategoryId, cancellationToken);
        if (categoryError != null)
        {
            return OperationResult<VideoResponse>.BadRequest(categoryError);
        }

        // URL исходного файла не меняется: он задаётся только Multipart Upload flow.
        video.Title = validation.Title;
        video.Description = validation.Description;
        if (request.HasThumbnailUrl)
        {
            video.ThumbnaiUrl = validation.ThumbnailUrl;
        }
        video.CategoryId = request.CategoryId;
        var wasPublic = video.Visibility == VideoVisibility.Public;
        if (request.Visibility is { } requestedVisibility)
        {
            // Публикация (Public/Unlisted) возможна только после успешной обработки видео.
            if (requestedVisibility is VideoVisibility.Public or VideoVisibility.Unlisted &&
                video.Visibility != requestedVisibility &&
                video.Status != VideoStatus.Ready)
            {
                return OperationResult<VideoResponse>.Conflict(
                    "Видео можно опубликовать только после завершения обработки");
            }

            video.Visibility = requestedVisibility;

            if (requestedVisibility is VideoVisibility.Public or VideoVisibility.Unlisted &&
                video.PublishedAt == null)
            {
                video.PublishedAt = DateTime.UtcNow;
            }
        }

        if (!wasPublic && video.Visibility == VideoVisibility.Public)
        {
            await _notifications.VideoPublishedAsync(video, DateTime.UtcNow, cancellationToken);
        }

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return OperationResult<VideoResponse>.Conflict("Данные видео изменились. Повторите сохранение");
        }

        return OperationResult<VideoResponse>.Success(ToResponse(video));
    }

    public async Task<OperationResult> DeleteMyAsync(
        Guid userId,
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var video = await _context.Videos
            .FirstOrDefaultAsync(v => v.Id == id && v.AuthorId == userId, cancellationToken);

        // Чужое видео не отличаем от несуществующего, чтобы не раскрывать его наличие.
        if (video == null)
        {
            return OperationResult.NotFound();
        }

        // Явно удаляем комментарии ветки (снизу вверх) вместе с реакциями,
        // чтобы поведение не зависело от каскада самоссылки на стороне БД.
        var commentIds = await _context.Comments
            .Where(c => c.VideoId == video.Id)
            .Select(c => c.Id)
            .ToListAsync(cancellationToken);

        await CommentCleanupHelper.RemoveBranchesAsync(_context, commentIds, cancellationToken);

        // Реакции на видео удаляем явно, не полагаясь только на каскад БД.
        var videoReactions = await _context.VideoReactions
            .Where(reaction => reaction.VideoId == video.Id)
            .ToListAsync(cancellationToken);
        if (videoReactions.Count > 0)
        {
            _context.VideoReactions.RemoveRange(videoReactions);
        }

        _context.Videos.Remove(video);
        await _context.SaveChangesAsync(cancellationToken);

        return OperationResult.Success();
    }

    private async Task<string?> CheckCategoryAsync(Guid categoryId, CancellationToken cancellationToken)
    {
        if (categoryId == Guid.Empty)
        {
            return "Категория обязательна";
        }

        var exists = await _context.Categories
            .AsNoTracking()
            .AnyAsync(c => c.Id == categoryId, cancellationToken);

        return exists ? null : "Категория не найдена";
    }

    private static (string? Error, string Title, string Description, string? ThumbnailUrl)
        ValidateVideoFields(string? title, string? description, string? thumbnailUrl, Guid categoryId)
    {
        var normalizedTitle = title?.Trim() ?? string.Empty;
        var normalizedDescription = description?.Trim() ?? string.Empty;
        var normalizedThumbnailUrl = string.IsNullOrWhiteSpace(thumbnailUrl) ? null : thumbnailUrl.Trim();

        if (normalizedTitle.Length == 0)
        {
            return ("Название видео обязательно", string.Empty, string.Empty, null);
        }

        if (normalizedTitle.Length > MaxTitleLength)
        {
            return ($"Название видео должно содержать не более {MaxTitleLength} символов",
                string.Empty, string.Empty, null);
        }

        if (normalizedDescription.Length > MaxDescriptionLength)
        {
            return ($"Описание видео должно содержать не более {MaxDescriptionLength} символов",
                string.Empty, string.Empty, null);
        }

        if (normalizedThumbnailUrl != null &&
            (normalizedThumbnailUrl.Length > MaxUrlLength || !IsValidHttpUrl(normalizedThumbnailUrl)))
        {
            return ("Ссылка на обложку должна быть корректным абсолютным URL (http или https)",
                string.Empty, string.Empty, null);
        }

        if (categoryId == Guid.Empty)
        {
            return ("Категория обязательна", string.Empty, string.Empty, null);
        }

        return (null, normalizedTitle, normalizedDescription, normalizedThumbnailUrl);
    }

    private static bool IsValidHttpUrl(string value)
    {
        return Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
               (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }

    private static readonly Expression<Func<Video, VideoResponse>> ResponseProjection = video =>
        new VideoResponse
        {
            Id = video.Id,
            Title = video.Title,
            Description = video.Description,
            VideoUrl = video.VideoUrl,
            ThumbnailUrl = video.CustomThumbnailKey != null || video.GeneratedThumbnailKey != null
                ? "/api/videos/" + video.Id.ToString() + "/thumbnail"
                : video.ThumbnaiUrl,
            HasCustomThumbnail = video.CustomThumbnailKey != null,
            Visibility = video.Visibility,
            ContentType = video.ContentType,
            IsReadyForPlayback = video.Status == VideoStatus.Ready,
            Status = video.Status,
            PublishedAt = video.PublishedAt,
            AuthorId = video.AuthorId,
            CategoryId = video.CategoryId,
            ViewsCount = video.ViewsCount,
            CreatedAt = video.CreatedAt
        };

    internal static readonly Func<Video, VideoResponse> ToResponse = ResponseProjection.Compile();
}
