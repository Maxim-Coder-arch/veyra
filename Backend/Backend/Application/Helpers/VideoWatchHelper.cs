using Backend.Application.Common;
using Backend.Application.Contracts.Videos;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Helpers;

public class VideoWatchHelper
{
    private readonly VideoHelper _videoHelper;

    public VideoWatchHelper(VideoHelper videoHelper)
    {
        _videoHelper = videoHelper;
    }

    /// <summary>
    /// Данные страницы просмотра: карточка видео, канал, агрегированные реакции и счётчик комментариев.
    /// Playback-сессия и S3-ключи сюда не попадают — за них отвечает отдельный playback flow.
    /// </summary>
    public async Task<OperationResult<VideoWatchPageResponse>> GetWatchPageAsync(
        Guid videoId,
        Guid? viewerId,
        CancellationToken cancellationToken = default)
    {
        if (videoId == Guid.Empty)
        {
            return OperationResult<VideoWatchPageResponse>.NotFound("Видео не найдено");
        }

        var currentUserId = viewerId ?? Guid.Empty;

        var page = await _videoHelper.AccessibleVideos(viewerId)
            .Where(v => v.Id == videoId)
            .Select(v => new VideoWatchPageResponse
            {
                Video = new WatchVideoResponse
                {
                    VideoId = v.Id,
                    Title = v.Title,
                    Description = v.Description,
                    ThumbnailUrl = v.CustomThumbnailKey != null || v.GeneratedThumbnailKey != null
                        ? "/api/videos/" + v.Id.ToString() + "/thumbnail"
                        : v.ThumbnaiUrl,
                    DurationSeconds = v.DurationSeconds,
                    PublishedAt = v.PublishedAt ?? v.CreatedAt,
                    ViewsCount = v.ViewsCount,
                    ContentType = v.ContentType,
                    CategoryId = v.CategoryId,
                    CategoryName = v.Category != null ? v.Category.Name : string.Empty
                },
                Channel = new WatchChannelResponse
                {
                    ChannelId = v.ChannelId,
                    ChannelName = v.Channel != null ? v.Channel.Name : string.Empty,
                    ChannelSlug = v.Channel != null ? v.Channel.Slug : string.Empty,
                    ChannelAvatarUrl = v.Channel != null ? v.Channel.AvatarUrl : null,
                    ChannelDescription = v.Channel != null ? v.Channel.Description : null,
                    SubscribersCount = v.Channel != null ? v.Channel.Subscriptions.Count() : 0,
                    IsSubscribedByCurrentUser = v.Channel != null &&
                                                v.Channel.Subscriptions.Any(s => s.UserId == currentUserId)
                },
                LikesCount = v.Reactions.Count(reaction => reaction.IsLike),
                DislikesCount = v.Reactions.Count(reaction => !reaction.IsLike),
                CurrentUserReaction = v.Reactions
                    .Where(reaction => reaction.UserId == currentUserId)
                    .Select(reaction => (bool?)reaction.IsLike)
                    .FirstOrDefault(),
                CommentsCount = v.Comments.Count(comment => !comment.IsDeleted)
            })
            .FirstOrDefaultAsync(cancellationToken);

        return page == null
            ? OperationResult<VideoWatchPageResponse>.NotFound("Видео не найдено")
            : OperationResult<VideoWatchPageResponse>.Success(page);
    }
}
