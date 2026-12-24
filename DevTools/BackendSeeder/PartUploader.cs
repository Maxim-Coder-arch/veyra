using System.Net.Http.Headers;

namespace BackendSeeder;

public interface IPartUploader
{
    /// <summary>Загружает одну часть файла по presigned URL хранилища.</summary>
    Task UploadPartAsync(Uri url, byte[] buffer, int length, CancellationToken cancellationToken = default);
}

/// <summary>
/// PUT части в S3 по presigned URL. Content-Type не задаём: ссылка подписана только на ключ,
/// uploadId и номер части; Content-Length выставляем явно, чтобы провайдер не получил chunked-запрос.
/// </summary>
public sealed class HttpPartUploader : IPartUploader, IDisposable
{
    private readonly HttpClient _client;

    public HttpPartUploader(HttpClient? client = null)
    {
        _client = client ?? new HttpClient(new SocketsHttpHandler
        {
            PooledConnectionLifetime = TimeSpan.FromMinutes(5)
        })
        {
            Timeout = TimeSpan.FromMinutes(10)
        };
    }

    public async Task UploadPartAsync(Uri url, byte[] buffer, int length, CancellationToken cancellationToken = default)
    {
        using var content = new ByteArrayContent(buffer, 0, length);
        content.Headers.ContentLength = length;
        content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");

        using var request = new HttpRequestMessage(HttpMethod.Put, url) { Content = content };
        using var response = await _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (body.Length > 500)
            {
                body = body[..500];
            }

            throw new InvalidOperationException(
                $"Хранилище отклонило часть (HTTP {(int)response.StatusCode}): {body}");
        }
    }

    public void Dispose() => _client.Dispose();
}
