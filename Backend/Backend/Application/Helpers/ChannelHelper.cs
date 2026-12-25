using System.Text.RegularExpressions;
using Backend.Application.Common;
using Backend.Application.Contracts.Channels;
using Backend.Application.Contracts.Common;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Helpers;

public class ChannelHelper
{
    public const int MaxNameLength = 100;
    public const int MinSlugLength = 3;
    public const int MaxSlugLength = 50;
    public const int MaxDescriptionLength = 1000;

    public const long MaxAvatarSizeBytes = 3 * 1024 * 1024;
    public const long MaxBannerSizeBytes = 5 * 1024 * 1024;

    private const int MaxImageSourceDimension = 4096;
    private const int MaxAvatarDimension = 1024;
    private const int MaxBannerWidth = 2560;
    private const int MaxBannerHeight = 1440;

    private static readonly Regex SlugRegex = new(
        "^[a-z0-9]+(?:-[a-z0-9]+)*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private readonly ApplicationDbContext _context;

    public ChannelHelper(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<OperationResult<List<ChannelResponse>>> GetAllAsync(
        Guid? viewerId = null,
        CancellationToken cancellationToken = default)
    {
        // Каналы пользователей со скрытым профилем или запретом поиска не показываются другим; владелец видит свой.
        var channels = await _context.Channels
            .AsNoTracking()
            .Include(c => c.User)
            .ThenInclude(u => u!.PrivacySettings)
            .Where(c => c.User == null ||
                        c.User.PrivacySettings == null ||
                        (c.User.PrivacySettings.IsProfilePublic && c.User.PrivacySettings.IsDiscoverable) ||
                        (viewerId != null && c.UserId == viewerId))
            .ToListAsync(cancellationToken);

        return OperationResult<List<ChannelResponse>>.Success(
            channels.Select(ToResponse).ToList());
    }

    internal static IQueryable<Channel> AccessibleChannels(ApplicationDbContext context, Guid? viewerId) =>
        context.Channels.AsNoTracking().Where(channel =>
            channel.User == null || channel.User.PrivacySettings == null ||
            channel.User.PrivacySettings.IsProfilePublic || channel.UserId == viewerId);

    public async Task<OperationResult<PagedResult<ChannelCatalogResponse>>> GetCatalogAsync(
        string? search, int page, int pageSize, CancellationToken cancellationToken)
    {
        if (page < 1 || pageSize is < 1 or > 24 || ((long)page - 1) * pageSize > int.MaxValue)
        {
            return OperationResult<PagedResult<ChannelCatalogResponse>>.BadRequest("Некорректные параметры страницы");
        }

        var term = search?.Trim().ToLowerInvariant();
        if (term?.Length > MaxNameLength)
        {
            return OperationResult<PagedResult<ChannelCatalogResponse>>.BadRequest("Слишком длинный поисковый запрос");
        }

        var channels = SearchCatalog(_context, term);
        var totalCount = await channels.CountAsync(cancellationToken);
        var items = await ProjectCatalogPage(channels, page, pageSize).ToListAsync(cancellationToken);

        return OperationResult<PagedResult<ChannelCatalogResponse>>.Success(new()
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = (int)Math.Ceiling((double)totalCount / pageSize)
        });
    }

    internal static IQueryable<Channel> SearchCatalog(ApplicationDbContext context, string? term)
    {
        var channels = AccessibleChannels(context, null).Where(channel =>
            channel.User == null || channel.User.PrivacySettings == null ||
            channel.User.PrivacySettings.IsDiscoverable);

        if (!string.IsNullOrEmpty(term))
        {
            if (term.StartsWith('@'))
            {
                var handle = term[1..];
                channels = channels.Where(channel => handle != "" && channel.Slug.Contains(handle));
            }
            else
            {
                channels = channels.Where(channel =>
                    channel.Name.ToLower().Contains(term) || channel.Slug.Contains(term));
            }
        }

        return channels;
    }

    internal static IQueryable<ChannelCatalogResponse> ProjectCatalogPage(
        IQueryable<Channel> channels, int page, int pageSize)
    {
        return channels
            .OrderBy(channel => channel.Slug)
            .ThenBy(channel => channel.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(channel => new ChannelCatalogResponse(
                channel.Id,
                channel.Name,
                channel.Slug,
                channel.Description,
                channel.AvatarUrl,
                channel.BannerUrl,
                channel.Subscriptions.Count(),
                channel.Videos
                    .Where(video => video.Status == VideoStatus.Ready &&
                        video.Visibility == VideoVisibility.Public &&
                        (video.Author == null || video.Author.PrivacySettings == null ||
                         video.Author.PrivacySettings.IsProfilePublic))
                    .OrderByDescending(video => video.PublishedAt ?? video.CreatedAt)
                    .ThenByDescending(video => video.Id)
                    .Take(4)
                    .Select(video => new ChannelPublicationPreview(
                        video.Id,
                        video.ContentType,
                        video.Title,
                        video.CustomThumbnailKey != null || video.GeneratedThumbnailKey != null
                            ? "/api/videos/" + video.Id.ToString() + "/thumbnail"
                            : video.ThumbnaiUrl,
                        video.PublishedAt ?? video.CreatedAt,
                        video.ViewsCount,
                        video.DurationSeconds))
                    .ToList()));
    }

    public async Task<OperationResult<PublicChannelResponse>> GetByIdAsync(
        Guid id,
        Guid? viewerId = null,
        CancellationToken cancellationToken = default)
    {
        var channel = await AccessibleChannels(_context, viewerId)
            .Where(item => item.Id == id)
            .Select(item => new PublicChannelResponse
            {
                Id = item.Id,
                UserId = item.UserId,
                Name = item.Name,
                Slug = item.Slug,
                Description = item.Description,
                AvatarUrl = item.AvatarUrl,
                BannerUrl = item.BannerUrl,
                SubscribersCount = item.Subscriptions.Count(),
                VideosCount = item.Videos.Count(video => video.Status == VideoStatus.Ready &&
                    video.Visibility == VideoVisibility.Public &&
                    (video.Author == null || video.Author.PrivacySettings == null ||
                     video.Author.PrivacySettings.IsProfilePublic || video.AuthorId == viewerId)),
                IsSubscribedByCurrentUser = viewerId != null &&
                    item.Subscriptions.Any(subscription => subscription.UserId == viewerId)
            })
            .FirstOrDefaultAsync(cancellationToken);

        return channel == null
            ? OperationResult<PublicChannelResponse>.NotFound()
            : OperationResult<PublicChannelResponse>.Success(channel);
    }

    public async Task<OperationResult<ChannelResponse>> GetMeAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var channel = await _context.Channels
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.UserId == userId, cancellationToken);

        if (channel == null)
        {
            return OperationResult<ChannelResponse>.NotFound("Канал не найден");
        }

        return OperationResult<ChannelResponse>.Success(ToResponse(channel));
    }

    public async Task<OperationResult<ChannelResponse>> UpdateMeAsync(
        Guid userId,
        UpdateChannelRequest request,
        CancellationToken cancellationToken = default)
    {
        var name = request.Name?.Trim() ?? string.Empty;
        var slug = request.Slug?.Trim().ToLowerInvariant() ?? string.Empty;
        var description = string.IsNullOrWhiteSpace(request.Description)
            ? null
            : request.Description.Trim();

        if (name.Length == 0)
        {
            return OperationResult<ChannelResponse>.BadRequest("Название канала обязательно");
        }

        if (name.Length > MaxNameLength)
        {
            return OperationResult<ChannelResponse>.BadRequest(
                $"Название канала должно содержать не более {MaxNameLength} символов");
        }

        if (slug.Length < MinSlugLength || slug.Length > MaxSlugLength)
        {
            return OperationResult<ChannelResponse>.BadRequest(
                $"Slug канала должен содержать от {MinSlugLength} до {MaxSlugLength} символов");
        }

        if (!SlugRegex.IsMatch(slug))
        {
            return OperationResult<ChannelResponse>.BadRequest(
                "Slug канала должен состоять из латинских букв, цифр и дефисов");
        }

        if (description != null && description.Length > MaxDescriptionLength)
        {
            return OperationResult<ChannelResponse>.BadRequest(
                $"Описание канала должно содержать не более {MaxDescriptionLength} символов");
        }

        var channel = await _context.Channels
            .FirstOrDefaultAsync(c => c.UserId == userId, cancellationToken);

        if (channel == null)
        {
            return OperationResult<ChannelResponse>.NotFound("Канал не найден");
        }

        var slugTaken = await _context.Channels
            .AnyAsync(c => c.UserId != userId && c.Slug.ToLower() == slug, cancellationToken);

        if (slugTaken)
        {
            return OperationResult<ChannelResponse>.Conflict("Канал с таким slug уже существует");
        }

        channel.Name = name;
        channel.Slug = slug;
        channel.Description = description;

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            return OperationResult<ChannelResponse>.Conflict("Канал с таким slug уже существует");
        }

        return OperationResult<ChannelResponse>.Success(ToResponse(channel));
    }

    public async Task<OperationResult<ChannelResponse>> UploadImageAsync(
        Guid userId,
        ChannelImageKind kind,
        byte[] content,
        CancellationToken cancellationToken = default)
    {
        var maxSize = kind == ChannelImageKind.Avatar ? MaxAvatarSizeBytes : MaxBannerSizeBytes;
        var maxSizeMb = maxSize / (1024 * 1024);

        if (content.Length == 0)
        {
            return OperationResult<ChannelResponse>.BadRequest("Файл не выбран");
        }

        if (content.Length > maxSize)
        {
            return OperationResult<ChannelResponse>.BadRequest(
                $"Размер файла не должен превышать {maxSizeMb} МБ");
        }

        var contentType = ImageProcessingHelper.DetectContentType(content);
        if (contentType == null)
        {
            return OperationResult<ChannelResponse>.BadRequest(
                ImageProcessingHelper.SupportedFormatsMessage);
        }

        var maxWidth = kind == ChannelImageKind.Avatar ? MaxAvatarDimension : MaxBannerWidth;
        var maxHeight = kind == ChannelImageKind.Avatar ? MaxAvatarDimension : MaxBannerHeight;

        var sanitized = ImageProcessingHelper.Reencode(
            content,
            contentType,
            MaxImageSourceDimension,
            maxWidth,
            maxHeight);

        if (sanitized == null)
        {
            return OperationResult<ChannelResponse>.BadRequest(
                "Не удалось обработать изображение или его размеры слишком велики");
        }

        var channel = await _context.Channels
            .FirstOrDefaultAsync(c => c.UserId == userId, cancellationToken);

        if (channel == null)
        {
            return OperationResult<ChannelResponse>.NotFound("Канал не найден");
        }

        var now = DateTime.UtcNow;
        var image = await _context.ChannelImages
            .FirstOrDefaultAsync(i => i.ChannelId == channel.Id && i.Kind == kind, cancellationToken);

        if (image == null)
        {
            image = new ChannelImage
            {
                ChannelId = channel.Id,
                Kind = kind,
                Content = sanitized,
                ContentType = contentType,
                UpdatedAt = now
            };

            _context.ChannelImages.Add(image);
        }
        else
        {
            // Замена выполняется в той же строке, поэтому старый файл не остаётся в хранилище.
            image.Content = sanitized;
            image.ContentType = contentType;
            image.UpdatedAt = now;
        }

        var url = BuildImageUrl(channel.Id, kind, now);
        if (kind == ChannelImageKind.Avatar)
        {
            channel.AvatarUrl = url;
        }
        else
        {
            channel.BannerUrl = url;
        }

        await _context.SaveChangesAsync(cancellationToken);

        return OperationResult<ChannelResponse>.Success(ToResponse(channel));
    }

    public async Task<OperationResult<ChannelImageFile>> GetImageAsync(
        Guid channelId,
        ChannelImageKind kind,
        Guid? viewerId = null,
        CancellationToken cancellationToken = default)
    {
        var channelAccess = await _context.Channels
            .AsNoTracking()
            .Where(c => c.Id == channelId)
            .Select(c => new
            {
                c.UserId,
                IsProfilePublic = c.User == null ||
                                  c.User.PrivacySettings == null ||
                                  c.User.PrivacySettings.IsProfilePublic
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (channelAccess == null)
        {
            return OperationResult<ChannelImageFile>.NotFound();
        }

        var isOwner = viewerId != null && channelAccess.UserId == viewerId;
        if (!isOwner && !channelAccess.IsProfilePublic)
        {
            return OperationResult<ChannelImageFile>.NotFound();
        }

        var image = await _context.ChannelImages
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.ChannelId == channelId && i.Kind == kind, cancellationToken);

        if (image == null)
        {
            return OperationResult<ChannelImageFile>.NotFound();
        }

        return OperationResult<ChannelImageFile>.Success(new ChannelImageFile
        {
            Content = image.Content,
            ContentType = image.ContentType
        });
    }

    public async Task<OperationResult<ChannelResponse>> DeleteImageAsync(
        Guid userId,
        ChannelImageKind kind,
        CancellationToken cancellationToken = default)
    {
        var channel = await _context.Channels
            .FirstOrDefaultAsync(c => c.UserId == userId, cancellationToken);

        if (channel == null)
        {
            return OperationResult<ChannelResponse>.NotFound("Канал не найден");
        }

        var image = await _context.ChannelImages
            .FirstOrDefaultAsync(i => i.ChannelId == channel.Id && i.Kind == kind, cancellationToken);

        if (image != null)
        {
            _context.ChannelImages.Remove(image);
        }

        if (kind == ChannelImageKind.Avatar)
        {
            channel.AvatarUrl = null;
        }
        else
        {
            channel.BannerUrl = null;
        }

        await _context.SaveChangesAsync(cancellationToken);

        return OperationResult<ChannelResponse>.Success(ToResponse(channel));
    }

    public async Task<OperationResult<ChannelStatsResponse>> GetMeStatsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var channelExists = await _context.Channels
            .AsNoTracking()
            .AnyAsync(c => c.UserId == userId, cancellationToken);

        if (!channelExists)
        {
            return OperationResult<ChannelStatsResponse>.NotFound("Канал не найден");
        }

        var videosCount = await _context.Videos
            .AsNoTracking()
            .CountAsync(v => v.AuthorId == userId, cancellationToken);

        var totalViews = await _context.Videos
            .AsNoTracking()
            .Where(v => v.AuthorId == userId)
            .SumAsync(v => (long?)v.ViewsCount, cancellationToken) ?? 0L;

        var commentsCount = await _context.Comments
            .AsNoTracking()
            .CountAsync(c => !c.IsDeleted && c.Video != null && c.Video.AuthorId == userId, cancellationToken);

        return OperationResult<ChannelStatsResponse>.Success(new ChannelStatsResponse
        {
            VideosCount = videosCount,
            TotalViews = totalViews,
            CommentsCount = commentsCount,
            AverageViews = videosCount == 0 ? 0 : (double)totalViews / videosCount
        });
    }

    public static string BuildImageUrl(Guid channelId, ChannelImageKind kind, DateTime updatedAt)
    {
        var segment = kind == ChannelImageKind.Avatar ? "avatar" : "banner";
        var utc = DateTime.SpecifyKind(updatedAt, DateTimeKind.Utc);
        var version = new DateTimeOffset(utc).ToUnixTimeMilliseconds();

        return $"/api/channel/{channelId}/{segment}?v={version}";
    }

    private static ChannelResponse ToResponse(Channel channel)
    {
        return new ChannelResponse
        {
            Id = channel.Id,
            UserId = channel.UserId,
            Name = channel.Name,
            Slug = channel.Slug,
            Description = channel.Description,
            AvatarUrl = channel.AvatarUrl,
            BannerUrl = channel.BannerUrl
        };
    }
}
