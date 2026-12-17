using System.Globalization;
using System.Net;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Backend.Application.Interfaces;

namespace Backend.Infrastructure.MediaStorage;

public class S3MediaStorage : IMediaStorage
{
    private static readonly TimeSpan MaxReadUrlLifetime = TimeSpan.FromDays(7);
    private static readonly TimeSpan MaxUploadPartUrlLifetime = TimeSpan.FromDays(7);

    // S3 допускает номера частей от 1 до 10 000.
    private const int MaxPartNumber = 10000;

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

    public async Task DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        await _client.DeleteObjectAsync(new DeleteObjectRequest
        {
            BucketName = _settings.Bucket,
            Key = MediaKey.Normalize(key)
        }, cancellationToken);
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

    public async Task<string> InitiateMultipartUploadAsync(
        string key,
        string? contentType = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var normalizedKey = MediaKey.Normalize(key);
        var request = new InitiateMultipartUploadRequest
        {
            BucketName = _settings.Bucket,
            Key = normalizedKey,
            ContentType = MediaContentType.Resolve(contentType, normalizedKey)
        };

        try
        {
            var response = await _client.InitiateMultipartUploadAsync(request, cancellationToken);
            if (string.IsNullOrWhiteSpace(response.UploadId))
            {
                throw new MediaStorageException("S3 media storage did not return a multipart upload identifier.");
            }

            return response.UploadId;
        }
        catch (AmazonS3Exception ex)
        {
            throw ToStorageException("initiate multipart upload", ex);
        }
    }

    public Task<MediaUploadPartUrl?> GetUploadPartUrlAsync(
        string key,
        string uploadId,
        int partNumber,
        TimeSpan expiresIn,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var normalizedKey = MediaKey.Normalize(key);
        ValidateUploadId(uploadId);

        if (partNumber < 1 || partNumber > MaxPartNumber)
        {
            throw new ArgumentOutOfRangeException(
                nameof(partNumber),
                $"Part number must be between 1 and {MaxPartNumber}.");
        }

        if (expiresIn <= TimeSpan.Zero || expiresIn > MaxUploadPartUrlLifetime)
        {
            throw new ArgumentOutOfRangeException(
                nameof(expiresIn),
                "Signed upload URL lifetime must be positive and must not exceed 7 days.");
        }

        var expiresAt = DateTimeOffset.UtcNow.Add(expiresIn);
        var request = new GetPreSignedUrlRequest
        {
            BucketName = _settings.Bucket,
            Key = normalizedKey,
            Verb = HttpVerb.PUT,
            UploadId = uploadId,
            PartNumber = partNumber,
            Expires = expiresAt.UtcDateTime
        };

        return GetUploadPartUrlCoreAsync(request, expiresAt, cancellationToken);
    }

    private async Task<MediaUploadPartUrl?> GetUploadPartUrlCoreAsync(
        GetPreSignedUrlRequest request,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var url = await _client.GetPreSignedURLAsync(request);
        return new MediaUploadPartUrl(new Uri(url), expiresAt);
    }

    public async Task<IReadOnlyList<MediaUploadedPart>> ListUploadedPartsAsync(
        string key,
        string uploadId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var normalizedKey = MediaKey.Normalize(key);
        ValidateUploadId(uploadId);

        var parts = new List<MediaUploadedPart>();
        string? marker = null;

        do
        {
            var request = new ListPartsRequest
            {
                BucketName = _settings.Bucket,
                Key = normalizedKey,
                UploadId = uploadId,
                PartNumberMarker = marker
            };

            ListPartsResponse response;
            try
            {
                response = await _client.ListPartsAsync(request, cancellationToken);
            }
            catch (AmazonS3Exception ex)
            {
                throw ToStorageException("list multipart upload parts", ex);
            }

            foreach (var part in response.Parts ?? new List<PartDetail>())
            {
                if (part.PartNumber is not { } partNumber || string.IsNullOrEmpty(part.ETag))
                {
                    continue;
                }

                parts.Add(new MediaUploadedPart(partNumber, part.ETag, part.Size ?? 0));
            }

            var nextMarker = response.IsTruncated == true
                ? response.NextPartNumberMarker?.ToString(CultureInfo.InvariantCulture)
                : null;

            // Защита от бесконечного цикла, если хранилище вернуло тот же маркер.
            if (nextMarker == marker)
            {
                break;
            }

            marker = nextMarker;
        }
        while (marker != null);

        parts.Sort((left, right) => left.PartNumber.CompareTo(right.PartNumber));
        return parts;
    }

    public async Task<MediaCompletedUpload> CompleteMultipartUploadAsync(
        string key,
        string uploadId,
        IReadOnlyList<MediaUploadedPart> parts,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        ArgumentNullException.ThrowIfNull(parts);
        var normalizedKey = MediaKey.Normalize(key);
        ValidateUploadId(uploadId);

        if (parts.Count == 0)
        {
            throw new ArgumentException("At least one part is required to complete a multipart upload.", nameof(parts));
        }

        var request = new CompleteMultipartUploadRequest
        {
            BucketName = _settings.Bucket,
            Key = normalizedKey,
            UploadId = uploadId,
            PartETags = parts
                .Select(part => new PartETag { PartNumber = part.PartNumber, ETag = part.ETag })
                .ToList()
        };

        try
        {
            var response = await _client.CompleteMultipartUploadAsync(request, cancellationToken);
            return new MediaCompletedUpload(response.ETag, parts.Sum(part => part.Size));
        }
        catch (AmazonS3Exception ex)
        {
            throw ToStorageException("complete multipart upload", ex);
        }
    }

    public async Task AbortMultipartUploadAsync(
        string key,
        string uploadId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var normalizedKey = MediaKey.Normalize(key);
        ValidateUploadId(uploadId);

        var request = new AbortMultipartUploadRequest
        {
            BucketName = _settings.Bucket,
            Key = normalizedKey,
            UploadId = uploadId
        };

        try
        {
            await _client.AbortMultipartUploadAsync(request, cancellationToken);
        }
        catch (AmazonS3Exception ex) when (IsUploadNotFound(ex))
        {
            // Прерывание идемпотентно: загрузки уже нет — цель достигнута.
        }
        catch (AmazonS3Exception ex)
        {
            throw ToStorageException("abort multipart upload", ex);
        }
    }

    private static void ValidateUploadId(string uploadId)
    {
        if (string.IsNullOrWhiteSpace(uploadId))
        {
            throw new ArgumentException("Multipart upload identifier must not be empty.", nameof(uploadId));
        }
    }

    private static MediaStorageException ToStorageException(string operation, AmazonS3Exception exception) =>
        new(
            $"S3 media storage failed to {operation}: {exception.ErrorCode ?? exception.Message}",
            IsUploadNotFound(exception),
            exception);

    private static bool IsNotFound(AmazonS3Exception exception) =>
        exception.StatusCode == HttpStatusCode.NotFound || exception.ErrorCode == "NoSuchKey";

    private static bool IsUploadNotFound(AmazonS3Exception exception) =>
        exception.ErrorCode == "NoSuchUpload" || exception.StatusCode == HttpStatusCode.NotFound;
}
