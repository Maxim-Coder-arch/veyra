namespace Backend.Application.Contracts.Videos;

/// <summary>Состояние сессии загрузки исходного файла видео.</summary>
public class VideoUploadSessionResponse
{
    public Guid Id { get; set; }

    public Guid VideoId { get; set; }

    /// <summary>Статус сессии загрузки (не статус обработки видео).</summary>
    public string Status { get; set; } = string.Empty;

    public string FileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public long FileSize { get; set; }

    public long PartSize { get; set; }

    public int TotalParts { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime ExpiresAt { get; set; }

    public DateTime? CompletedAt { get; set; }

    /// <summary>Части, уже принятые хранилищем (по данным хранилища, а не клиента).</summary>
    public List<VideoUploadPartResponse> UploadedParts { get; set; } = new();
}

/// <summary>Загруженная часть multipart-загрузки.</summary>
public class VideoUploadPartResponse
{
    public int PartNumber { get; set; }

    public long Size { get; set; }
}
