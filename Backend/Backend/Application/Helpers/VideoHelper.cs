using Backend.Application.Common;
using Backend.Application.Contracts.Common;
using Backend.Application.Contracts.Videos;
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

    public VideoHelper(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<OperationResult<List<VideoResponse>>> GetAllAsync(
        Guid? viewerId = null,
        CancellationToken cancellationToken = default)
    {
        // В общей выдаче — только готовые публичные видео.
        // Видео авторов со скрытым профилем не показываются другим; владелец видит свои.
        var hiddenAuthorIds = GetHiddenAuthorIds();
        var videos = await _context.Videos
            .AsNoTracking()
            .Where(v => v.Status == VideoStatus.Ready && v.Visibility == VideoVisibility.Public)
            .Where(v => !hiddenAuthorIds.Contains(v.AuthorId) ||
                        (viewerId != null && v.AuthorId == viewerId))
            .ToListAsync(cancellationToken);

        return OperationResult<List<VideoResponse>>.Success(
            videos.Select(ToResponse).ToList());
    }

    public async Task<OperationResult<VideoResponse>> GetByIdAsync(
        Guid id,
        Guid? viewerId = null,
        CancellationToken cancellationToken = default)
    {
        var video = await _context.Videos
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == id, cancellationToken);

        if (video == null)
        {
            return OperationResult<VideoResponse>.NotFound();
        }

        var isOwner = viewerId != null && video.AuthorId == viewerId;
        if (!isOwner)
        {
            // Видео скрытого автора, неготовое видео и приватное видео
            // неотличимы от несуществующего. Unlisted доступно по прямой ссылке.
            if (GetHiddenAuthorIds().Contains(video.AuthorId) ||
                !CanAccess(video.Status, video.Visibility, isOwner))
            {
                return OperationResult<VideoResponse>.NotFound();
            }
        }

        return OperationResult<VideoResponse>.Success(ToResponse(video));
    }

    /// <summary>
    /// Правило доступа к видео по прямой ссылке: готовое видео с видимостью Public/Unlisted
    /// доступно всем, Private и неготовые статусы — только владельцу.
    /// Приватность профиля автора проверяется отдельно.
    /// </summary>
    public static bool CanAccess(VideoStatus status, VideoVisibility visibility, bool isOwner) =>
        isOwner || (status == VideoStatus.Ready && visibility != VideoVisibility.Private);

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
        CancellationToken cancellationToken = default)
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

        var totalCount = await query.CountAsync(cancellationToken);

        var ordered = descending.Value
            ? query.OrderByDescending(v => v.CreatedAt).ThenByDescending(v => v.Id)
            : query.OrderBy(v => v.CreatedAt).ThenBy(v => v.Id);

        var items = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(v => new VideoResponse
            {
                Id = v.Id,
                Title = v.Title,
                Description = v.Description,
                VideoUrl = v.VideoUrl,
                ThumbnailUrl = v.ThumbnaiUrl,
                AuthorId = v.AuthorId,
                CategoryId = v.CategoryId,
                ViewsCount = v.ViewsCount,
                CreatedAt = v.CreatedAt
            })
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

    public async Task<OperationResult<VideoResponse>> CreateAsync(
        CreateVideoRequest request,
        Guid authorId,
        CancellationToken cancellationToken = default)
    {
        var validation = ValidateVideoFields(
            request.Title,
            request.Description,
            request.VideoUrl,
            request.ThumbnailUrl,
            request.CategoryId);

        if (validation.Error != null)
        {
            return OperationResult<VideoResponse>.BadRequest(validation.Error);
        }

        var categoryError = await CheckCategoryAsync(request.CategoryId, cancellationToken);
        if (categoryError != null)
        {
            return OperationResult<VideoResponse>.BadRequest(categoryError);
        }

        var channelId = await _context.Channels
            .AsNoTracking()
            .Where(c => c.UserId == authorId)
            .Select(c => (Guid?)c.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (channelId == null)
        {
            return OperationResult<VideoResponse>.NotFound("Канал автора не найден");
        }

        var video = new Video
        {
            Id = Guid.NewGuid(),
            Title = validation.Title,
            Description = validation.Description,
            VideoUrl = validation.VideoUrl,
            ThumbnaiUrl = validation.ThumbnailUrl,
            CategoryId = request.CategoryId,
            AuthorId = authorId,
            ChannelId = channelId.Value,
            ViewsCount = 0,
            CreatedAt = DateTime.UtcNow
        };

        _context.Videos.Add(video);
        await _context.SaveChangesAsync(cancellationToken);

        return OperationResult<VideoResponse>.Created(ToResponse(video));
    }

    public async Task<OperationResult<VideoResponse>> UpdateMyAsync(
        Guid userId,
        Guid id,
        UpdateVideoRequest request,
        CancellationToken cancellationToken = default)
    {
        var validation = ValidateVideoFields(
            request.Title,
            request.Description,
            request.VideoUrl,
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

        video.Title = validation.Title;
        video.Description = validation.Description;
        video.VideoUrl = validation.VideoUrl;
        video.ThumbnaiUrl = validation.ThumbnailUrl;
        video.CategoryId = request.CategoryId;

        await _context.SaveChangesAsync(cancellationToken);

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

        // Явно удаляем комментарии, чтобы поведение не зависело от каскада на стороне БД.
        var comments = await _context.Comments
            .Where(c => c.VideoId == video.Id)
            .ToListAsync(cancellationToken);

        if (comments.Count > 0)
        {
            _context.Comments.RemoveRange(comments);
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

    private static (string? Error, string Title, string Description, string VideoUrl, string? ThumbnailUrl)
        ValidateVideoFields(string? title, string? description, string? videoUrl, string? thumbnailUrl, Guid categoryId)
    {
        var normalizedTitle = title?.Trim() ?? string.Empty;
        var normalizedDescription = description?.Trim() ?? string.Empty;
        var normalizedVideoUrl = videoUrl?.Trim() ?? string.Empty;
        var normalizedThumbnailUrl = string.IsNullOrWhiteSpace(thumbnailUrl) ? null : thumbnailUrl.Trim();

        if (normalizedTitle.Length == 0)
        {
            return ("Название видео обязательно", string.Empty, string.Empty, string.Empty, null);
        }

        if (normalizedTitle.Length > MaxTitleLength)
        {
            return ($"Название видео должно содержать не более {MaxTitleLength} символов",
                string.Empty, string.Empty, string.Empty, null);
        }

        if (normalizedDescription.Length > MaxDescriptionLength)
        {
            return ($"Описание видео должно содержать не более {MaxDescriptionLength} символов",
                string.Empty, string.Empty, string.Empty, null);
        }

        if (normalizedVideoUrl.Length == 0)
        {
            return ("Ссылка на видео обязательна", string.Empty, string.Empty, string.Empty, null);
        }

        if (normalizedVideoUrl.Length > MaxUrlLength || !IsValidHttpUrl(normalizedVideoUrl))
        {
            return ("Ссылка на видео должна быть корректным абсолютным URL (http или https)",
                string.Empty, string.Empty, string.Empty, null);
        }

        if (normalizedThumbnailUrl != null &&
            (normalizedThumbnailUrl.Length > MaxUrlLength || !IsValidHttpUrl(normalizedThumbnailUrl)))
        {
            return ("Ссылка на обложку должна быть корректным абсолютным URL (http или https)",
                string.Empty, string.Empty, string.Empty, null);
        }

        if (categoryId == Guid.Empty)
        {
            return ("Категория обязательна", string.Empty, string.Empty, string.Empty, null);
        }

        return (null, normalizedTitle, normalizedDescription, normalizedVideoUrl, normalizedThumbnailUrl);
    }

    private static bool IsValidHttpUrl(string value)
    {
        return Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
               (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }

    private static VideoResponse ToResponse(Video video)
    {
        return new VideoResponse
        {
            Id = video.Id,
            Title = video.Title,
            Description = video.Description,
            VideoUrl = video.VideoUrl,
            ThumbnailUrl = video.ThumbnaiUrl,
            AuthorId = video.AuthorId,
            CategoryId = video.CategoryId,
            ViewsCount = video.ViewsCount,
            CreatedAt = video.CreatedAt
        };
    }
}
