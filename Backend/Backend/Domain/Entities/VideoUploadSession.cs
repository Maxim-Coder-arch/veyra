using Backend.Domain.Enums;

namespace Backend.Domain.Entities;

/// <summary>
/// Сессия прямой Multipart-загрузки исходного файла видео в хранилище.
/// Статусы сессии не совпадают со статусами обработки видео.
/// </summary>
public class VideoUploadSession
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid VideoId { get; set; }
    public Guid UserId { get; set; }

    public string StorageUploadId { get; set; } = string.Empty;
    public string StorageKey { get; set; } = string.Empty;

    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public long PartSize { get; set; }
    public int TotalParts { get; set; }

    public VideoUploadStatus Status { get; set; } = VideoUploadStatus.Initiated;

    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    public Video? Video { get; set; }
    public User? User { get; set; }
}
