namespace Backend.Domain.Entities;

public class Video
{
    public Guid Id { get; set; }

    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public string VideoUrl { get; set; } = string.Empty;
    public string? ThumbnaiUrl { get; set; }

    public Guid AuthorId { get; set; }
    public Guid CategoryId { get; set; }

    public long ViewsCount { get; set; }

    public DateTime CreatedAt { get; set; }

    public Category? Category { get; set; } = null!;
}
