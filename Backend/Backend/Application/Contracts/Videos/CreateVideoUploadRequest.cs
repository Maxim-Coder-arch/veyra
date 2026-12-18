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

    public string ContentType { get; set; } = string.Empty;

    public long FileSize { get; set; }
}
