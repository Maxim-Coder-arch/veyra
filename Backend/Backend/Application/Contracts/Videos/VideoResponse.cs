using Backend.Domain.Enums;

namespace Backend.Application.Contracts.Videos
{
    public class VideoResponse
    {
        public Guid Id { get; set; }

        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;

        public string VideoUrl { get; set; } = string.Empty;
        public string? ThumbnailUrl { get; set; }

        public bool HasCustomThumbnail { get; set; }
        public VideoVisibility Visibility { get; set; }
        public VideoContentType ContentType { get; set; }
        public VideoStatus Status { get; set; }
        public DateTime? PublishedAt { get; set; }
        public bool IsReadyForPlayback { get; set; }

        public Guid AuthorId { get; set; }
        public Guid CategoryId { get; set; }

        public long ViewsCount { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
