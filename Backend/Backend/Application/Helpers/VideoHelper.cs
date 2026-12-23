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
        string? status = null,
        string? search = null,
        VideoContentType? contentType = null,
        VideoVisibility? visibility = null)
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
        sortOrder = string.IsNullOrEmpty(sortOrder) ? "date_desc" : sortOrder;
        if (!StudioVideoListQuery.IsSort(sortOrder))
            return OperationResult<PagedResult<VideoResponse>>.BadRequest("Некорректный параметр сортировки");

        var title = search?.Trim().ToLowerInvariant() ?? string.Empty;
        if (title.Length > StudioVideoListQuery.MaxSearchLength)
            return OperationResult<PagedResult<VideoResponse>>.BadRequest("Поиск по названию ограничен 200 символами");

        if (!StudioContentFilter.IsValid(status) ||
            (contentType is { } type && !Enum.IsDefined(type)) ||
            (visibility is { } access && !Enum.IsDefined(access)))
            return OperationResult<PagedResult<VideoResponse>>.BadRequest("Некорректный фильтр контента");

        var query = StudioVideoListQuery.Filter(OwnedVideos(_context, userId).AsNoTracking(),
            title, categoryId, contentType, visibility, status, DateTime.UtcNow);
        var totalCount = await query.CountAsync(cancellationToken);
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        page = Math.Min(page, Math.Max(1, totalPages));

        var items = await StudioVideoListQuery.Sort(query, sortOrder)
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
            TotalPages = totalPages
        });
    }

    internal static IQueryable<Video> OwnedVideos(ApplicationDbContext context, Guid userId) =>
        context.Videos.Where(video => video.AuthorId == userId && video.Channel != null && video.Channel.UserId == userId);

    public async Task<OperationResult<VideoResponse>> GetMyByIdAsync(
        Guid userId,
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var video = await OwnedVideos(_context, userId).AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == id, cancellationToken);

        if (video == null)
        {
            return OperationResult<VideoResponse>.NotFound();
        }

        return OperationResult<VideoResponse>.Success(ToResponse(video));
    }

    public Task<OperationResult<VideoResponse>> UpdateMyAsync(
        Guid userId,
        Guid id,
        UpdateVideoRequest request,
        CancellationToken cancellationToken = default) =>
        UserWriteTransaction.RunAsync(_context, userId,
            () => UpdateMyCoreAsync(userId, id, request, cancellationToken), cancellationToken);

    private async Task<OperationResult<VideoResponse>> UpdateMyCoreAsync(
        Guid userId, Guid id, UpdateVideoRequest request, CancellationToken cancellationToken)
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

        var video = await OwnedVideos(_context, userId)
            .FirstOrDefaultAsync(v => v.Id == id, cancellationToken);

        // Чужое видео не отличаем от несуществующего, чтобы не раскрывать его наличие.
        if (video == null)
        {
            return OperationResult<VideoResponse>.NotFound();
        }

        if (request.Expected is { } expected &&
            (video.Title != expected.Title || video.Description != expected.Description ||
             video.CategoryId != expected.CategoryId || video.Visibility != expected.Visibility))
        {
            return OperationResult<VideoResponse>.Conflict("Данные видео изменились. Загрузите актуальную версию.");
        }

        if (CannotChangeVisibility(video, request.Visibility))
            return PublishingConflict();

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
        return await StoreVideoUpdateAsync(video, request.Visibility, cancellationToken);
    }

    public Task<OperationResult<VideoResponse>> UpdateVisibilityAsync(
        Guid userId, Guid id, UpdateVideoVisibilityRequest request, CancellationToken cancellationToken) =>
        UserWriteTransaction.RunAsync(_context, userId, async () =>
        {
            if (request.Visibility is not { } visibility || !Enum.IsDefined(visibility) ||
                request.ExpectedVisibility is not { } expected || !Enum.IsDefined(expected))
                return OperationResult<VideoResponse>.BadRequest("Недопустимая видимость видео");

            var video = await OwnedVideos(_context, userId)
                .FirstOrDefaultAsync(video => video.Id == id, cancellationToken);
            if (video == null) return OperationResult<VideoResponse>.NotFound();

            if (video.Visibility != expected && video.Visibility != visibility)
                return OperationResult<VideoResponse>.Conflict("Видимость уже изменена. Обновите список.");

            if (CannotChangeVisibility(video, visibility)) return PublishingConflict();
            return await StoreVideoUpdateAsync(video, visibility, cancellationToken);
        }, cancellationToken);

    private static bool CannotChangeVisibility(Video video, VideoVisibility? requested) =>
        requested is VideoVisibility.Public or VideoVisibility.Unlisted &&
        video.Visibility != requested && video.Status != VideoStatus.Ready;

    private static OperationResult<VideoResponse> PublishingConflict() =>
        OperationResult<VideoResponse>.Conflict("Видео можно опубликовать только после завершения обработки");

    private async Task<OperationResult<VideoResponse>> StoreVideoUpdateAsync(
        Video video, VideoVisibility? visibility, CancellationToken cancellationToken)
    {
        var wasPublic = video.Visibility == VideoVisibility.Public;
        if (visibility is { } requested)
        {
            video.Visibility = requested;
            if (video.Status == VideoStatus.Ready && requested is VideoVisibility.Public or VideoVisibility.Unlisted)
                video.PublishedAt ??= DateTime.UtcNow;
        }

        if (!wasPublic && video.Visibility == VideoVisibility.Public)
            await _notifications.VideoPublishedAsync(video, DateTime.UtcNow, cancellationToken);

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

    public Task<OperationResult> DeleteMyAsync(Guid userId, Guid id, CancellationToken cancellationToken = default) =>
        UserWriteTransaction.RunAsync(_context, userId,
            () => DeleteMyCoreAsync(userId, id, cancellationToken), cancellationToken);

    private async Task<OperationResult> DeleteMyCoreAsync(Guid userId, Guid id, CancellationToken cancellationToken)
    {
        var video = await OwnedVideos(_context, userId)
            .FirstOrDefaultAsync(v => v.Id == id, cancellationToken);

        // Чужое видео не отличаем от несуществующего, чтобы не раскрывать его наличие.
        if (video == null)
        {
            return OperationResult.NotFound();
        }

        if (video.Status == VideoStatus.Uploading)
        {
            return OperationResult.Conflict("Сначала отмените загрузку в разделе загрузок");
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
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return OperationResult.Conflict("Состояние материала изменилось. Обновите список.");
        }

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
