using Backend.Domain.Enums;

namespace Backend.Domain.Entities;

public class Video
{
    public Guid Id { get; set; }

    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public string VideoUrl { get; set; } = string.Empty;
    public string? ThumbnaiUrl { get; set; }

    public Guid AuthorId { get; set; }
    public Guid ChannelId { get; set; }
    public Guid CategoryId { get; set; }

    public VideoContentType ContentType { get; set; } = VideoContentType.Video;
    public VideoStatus Status { get; set; } = VideoStatus.Ready;
    public VideoVisibility Visibility { get; set; } = VideoVisibility.Private;

    public int? DurationSeconds { get; set; }
    public long? FileSizeBytes { get; set; }
    public int? Width { get; set; }
    public int? Height { get; set; }
    public DateTime? PublishedAt { get; set; }
    public DateTime? PublicationNotificationAt { get; set; }

    public string? OriginalFileKey { get; set; }
    public string? CustomThumbnailKey { get; set; }
    public string? GeneratedThumbnailKey { get; set; }

    public long ViewsCount { get; set; }

    public DateTime CreatedAt { get; set; }

    // Пользовательская обложка приоритетнее автоматически созданной из первого кадра.
    public string? ThumbnailKey => CustomThumbnailKey ?? GeneratedThumbnailKey;

    public Category? Category { get; set; } = null!;
    public User? Author { get; set; }
    public Channel? Channel { get; set; }
    public ICollection<Comment> Comments { get; set; } = new List<Comment>();
    public ICollection<VideoReaction> Reactions { get; set; } = new List<VideoReaction>();
    public ICollection<VideoView> Views { get; set; } = new List<VideoView>();
    public ICollection<VideoVariant> Variants { get; set; } = new List<VideoVariant>();
}
