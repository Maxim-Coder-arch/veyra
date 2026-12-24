using Backend.Domain.Enums;

namespace Backend.Domain.Entities;

public class VideoVariant
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid VideoId { get; set; }

    public VideoVariantFormat Format { get; set; } = VideoVariantFormat.Mp4;

    public int Width { get; set; }
    public int Height { get; set; }
    public int BitrateKbps { get; set; }
    public string? Codec { get; set; }

    // Ключ объекта в хранилище, сам файл в БД не хранится.
    public string FileKey { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Video? Video { get; set; }
}
