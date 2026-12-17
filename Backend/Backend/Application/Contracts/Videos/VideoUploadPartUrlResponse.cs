namespace Backend.Application.Contracts.Videos;

/// <summary>Временная ссылка для загрузки части файла методом PUT.</summary>
public class VideoUploadPartUrlResponse
{
    public int PartNumber { get; set; }

    public string Url { get; set; } = string.Empty;

    public DateTime ExpiresAt { get; set; }
}
