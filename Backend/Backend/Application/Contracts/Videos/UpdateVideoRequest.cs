using Backend.Domain.Enums;

namespace Backend.Application.Contracts.Videos;

public class UpdateVideoRequest
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    private string? _thumbnailUrl;

    public string? ThumbnailUrl
    {
        get => _thumbnailUrl;
        set
        {
            _thumbnailUrl = value;
            HasThumbnailUrl = true;
        }
    }

    internal bool HasThumbnailUrl { get; private set; }

    public VideoVisibility? Visibility { get; set; }

    public Guid CategoryId { get; set; }
}
