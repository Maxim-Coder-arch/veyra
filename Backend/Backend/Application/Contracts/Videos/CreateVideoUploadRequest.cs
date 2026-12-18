using Backend.Domain.Enums;

namespace Backend.Application.Contracts.Videos;

/// <summary>Запрос на создание сессии прямой multipart-загрузки исходного файла видео.</summary>
public class CreateVideoUploadRequest
{
    /// <summary>Название черновика видео. Если не указано, берётся имя файла.</summary>
    public string? Title { get; set; }

    public VideoVisibility Visibility { get; set; } = VideoVisibility.Private;

    public Guid CategoryId { get; set; }

    public string FileName { get; set; } = string.Empty;

    /// <summary>
    /// Тип контента: Video или Short. Если не указан, используется Video.
    /// Для обратной совместимости допускается MIME-тип файла (например, video/mp4).
    /// </summary>
    public string? ContentType { get; set; }

    /// <summary>MIME-тип исходного файла. Если не указан, берётся из ContentType.</summary>
    public string? MimeType { get; set; }

    public long FileSize { get; set; }
}
