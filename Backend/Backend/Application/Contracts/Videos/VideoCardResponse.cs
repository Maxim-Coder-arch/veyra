using Backend.Domain.Enums;

namespace Backend.Application.Contracts.Videos;

public class VideoCardResponse
{
    public Guid VideoId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? ThumbnailUrl { get; set; }
    public int? DurationSeconds { get; set; }
    public VideoContentType ContentType { get; set; }
    public DateTime PublishedAt { get; set; }
    public long ViewsCount { get; set; }
    public int LikesCount { get; set; }
    public int DislikesCount { get; set; }
    public Guid CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public Guid ChannelId { get; set; }
    public string ChannelName { get; set; } = string.Empty;
    public string ChannelSlug { get; set; } = string.Empty;
    public string? ChannelAvatarUrl { get; set; }
    public Guid AuthorId { get; set; }
    public string AuthorName { get; set; } = string.Empty;
    public string? AuthorAvatarUrl { get; set; }
}
