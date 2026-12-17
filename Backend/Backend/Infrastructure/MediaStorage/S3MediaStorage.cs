using System.Net;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Backend.Application.Interfaces;

namespace Backend.Infrastructure.MediaStorage;

public class S3MediaStorage : IMediaStorage
{
    private static readonly TimeSpan MaxReadUrlLifetime = TimeSpan.FromDays(7);

    private readonly IAmazonS3 _client;
    private readonly S3MediaStorageSettings _settings;

    public S3MediaStorage(IAmazonS3 client, S3MediaStorageSettings settings)
    {
        _client = client;
        _settings = settings;
    }

    /// <summary>Создаёт S3-клиент для S3-совместимого хранилища (Timeweb Cloud).</summary>
    public static IAmazonS3 CreateClient(S3MediaStorageSettings settings)
    {
        var config = new AmazonS3Config
        {
            ServiceURL = settings.Endpoint,
            // В AWS SDK v4 RegionEndpoint и ServiceURL взаимоисключающие, поэтому регион
            // для подписи запросов задаётся отдельно.
            AuthenticationRegion = settings.Region,
            // S3-совместимые хранилища адресуют бакет в пути, а не в поддомене.
            ForcePathStyle = true,
            // Не отправляем контрольные суммы, которые поддерживает не каждое S3-совместимое хранилище.
            RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
            ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED
        };

        return new AmazonS3Client(new BasicAWSCredentials(settings.AccessKey, settings.SecretKey), config);
    }

    public async Task SaveAsync(
        string key,
        Stream content,
        string? contentType = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);
        cancellationToken.ThrowIfCancellationRequested();

        var normalizedKey = MediaKey.Normalize(key);
        var resolvedContentType = MediaContentType.Resolve(contentType, normalizedKey);

        if (TryGetContentLength(content, out var contentLength))
        {
            await PutObjectAsync(normalizedKey, content, contentLength, resolvedContentType, cancellationToken);
            return;
        }

        // PutObject требует Content-Length. Поток без длины спуливаем во временный файл,
        // чтобы не держать весь объект в памяти.
        var tempPath = Path.Combine(Path.GetTempPath(), $"veyra-s3-upload-{Guid.NewGuid():N}.tmp");
        try
        {
            await using (var tempFile = new FileStream(
                             tempPath,
                             FileMode.CreateNew,
                             FileAccess.Write,
                             FileShare.None,
                             bufferSize: 81920,
                             FileOptions.Asynchronous | FileOptions.SequentialScan))
            {
                await content.CopyToAsync(tempFile, cancellationToken);
                await tempFile.FlushAsync(cancellationToken);
            }

            await using (var uploadStream = new FileStream(
                             tempPath,
                             FileMode.Open,
                             FileAccess.Read,
                             FileShare.Read,
                             bufferSize: 81920,
                             FileOptions.Asynchronous | FileOptions.SequentialScan))
            {
                await PutObjectAsync(normalizedKey, uploadStream, uploadStream.Length, resolvedContentType, cancellationToken);
            }
        }
        finally
        {
            TryDelete(tempPath);
        }
    }

    private async Task PutObjectAsync(
        string normalizedKey,
        Stream content,
        long contentLength,
        string contentType,
        CancellationToken cancellationToken)
    {
        var request = new PutObjectRequest
        {
            BucketName = _settings.Bucket,
            Key = normalizedKey,
            InputStream = content,
            ContentType = contentType,
            AutoCloseStream = false
        };
        request.Headers.ContentLength = contentLength;

        await _client.PutObjectAsync(request, cancellationToken);
    }

    private static bool TryGetContentLength(Stream content, out long contentLength)
    {
        try
        {
            if (content.CanSeek)
            {
                contentLength = content.Length - content.Position;
                return contentLength >= 0;
            }

            contentLength = content.Length;
            return contentLength >= 0;
        }
        catch (NotSupportedException)
        {
            contentLength = 0;
            return false;
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (IOException)
        {
            // Очистка временного файла не должна скрывать исходную ошибку загрузки.
        }
        catch (UnauthorizedAccessException)
        {
            // Очистка временного файла не должна скрывать исходную ошибку загрузки.
        }
    }

    public async Task<MediaFile?> OpenReadAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var request = new GetObjectRequest
        {
            BucketName = _settings.Bucket,
            Key = MediaKey.Normalize(key)
        };

        try
        {
            var response = await _client.GetObjectAsync(request, cancellationToken);
            return new MediaFile(response.ResponseStream, response.Headers.ContentType, response.Headers.ContentLength);
        }
        catch (AmazonS3Exception ex) when (IsNotFound(ex))
        {
            return null;
        }
    }

    public async Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var request = new GetObjectMetadataRequest
        {
            BucketName = _settings.Bucket,
            Key = MediaKey.Normalize(key)
        };

        try
        {
            await _client.GetObjectMetadataAsync(request, cancellationToken);
            return true;
        }
        catch (AmazonS3Exception ex) when (IsNotFound(ex))
        {
            return false;
        }
    }

    public async Task<bool> DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var normalizedKey = MediaKey.Normalize(key);
        if (!await ExistsAsync(normalizedKey, cancellationToken))
        {
            return false;
        }

        await _client.DeleteObjectAsync(new DeleteObjectRequest
        {
            BucketName = _settings.Bucket,
            Key = normalizedKey
        }, cancellationToken);
        return true;
    }

    public async Task<MediaReadUrl?> GetReadUrlAsync(
        string key,
        TimeSpan expiresIn,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (expiresIn <= TimeSpan.Zero || expiresIn > MaxReadUrlLifetime)
        {
            throw new ArgumentOutOfRangeException(
                nameof(expiresIn),
                "Signed read URL lifetime must be positive and must not exceed 7 days.");
        }

        var expiresAt = DateTimeOffset.UtcNow.Add(expiresIn);
        var request = new GetPreSignedUrlRequest
        {
            BucketName = _settings.Bucket,
            Key = MediaKey.Normalize(key),
            Verb = HttpVerb.GET,
            Expires = expiresAt.UtcDateTime
        };

        var url = await _client.GetPreSignedURLAsync(request);
        return new MediaReadUrl(new Uri(url), expiresAt);
    }

    private static bool IsNotFound(AmazonS3Exception exception) =>
        exception.StatusCode == HttpStatusCode.NotFound || exception.ErrorCode == "NoSuchKey";
}
