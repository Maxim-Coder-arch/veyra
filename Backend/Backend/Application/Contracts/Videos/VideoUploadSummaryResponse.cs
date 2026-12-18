namespace Backend.Application.Contracts.Videos;

/// <summary>
/// Краткая информация об активной сессии загрузки исходного файла видео.
/// Не содержит внутренних ключей хранилища и идентификаторов multipart-загрузки.
/// </summary>
public class VideoUploadSummaryResponse
{
    public Guid Id { get; set; }

    public Guid VideoId { get; set; }

    public string Status { get; set; } = string.Empty;

    public string FileName { get; set; } = string.Empty;

    public long FileSize { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime ExpiresAt { get; set; }
}
