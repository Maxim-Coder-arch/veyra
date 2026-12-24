namespace Backend.Application.Contracts.Videos;

/// <summary>Запрос временных ссылок на загрузку частей файла.</summary>
public class RequestVideoUploadPartUrlsRequest
{
    public List<int> PartNumbers { get; set; } = new();
}
