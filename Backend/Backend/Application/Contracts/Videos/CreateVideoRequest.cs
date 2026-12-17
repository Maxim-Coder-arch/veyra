namespace Backend.Application.Contracts.Videos
{
    public class CreateVideoRequest
    {
        public string Title { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public string VideoUrl { get; set; } = string.Empty;

        public string? ThumbnailUrl { get; set; }

        public Guid CategoryId { get; set; }
    }
}
