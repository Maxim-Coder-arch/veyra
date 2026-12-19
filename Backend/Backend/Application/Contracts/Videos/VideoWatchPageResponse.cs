using Backend.Domain.Enums;

namespace Backend.Application.Contracts.Videos
{
    public class VideoWatchPageResponse
    {
        public WatchVideoResponse Video { get; set; } = new();
        public WatchChannelResponse Channel { get; set; } = new();

        public int LikesCount { get; set; }
        public int DislikesCount { get; set; }
        public bool? CurrentUserReaction { get; set; }

        // Комментарии с учётом мягкого удаления (удалённые не считаются).
        public int CommentsCount { get; set; }
    }

    public class WatchVideoResponse
    {
        public Guid VideoId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string? ThumbnailUrl { get; set; }
        public int? DurationSeconds { get; set; }
        public DateTime PublishedAt { get; set; }
        public long ViewsCount { get; set; }
        public VideoContentType ContentType { get; set; }
        public Guid CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
    }

    public class WatchChannelResponse
    {
        public Guid ChannelId { get; set; }
        public string ChannelName { get; set; } = string.Empty;
        public string ChannelSlug { get; set; } = string.Empty;
        public string? ChannelAvatarUrl { get; set; }
        public string? ChannelDescription { get; set; }
        public int SubscribersCount { get; set; }
        public bool IsSubscribedByCurrentUser { get; set; }
    }
}
