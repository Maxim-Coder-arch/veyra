using Backend.Application.Interfaces;

namespace Backend.Tests;

/// <summary>
/// Тестовое хранилище медиафайлов: имитирует multipart-загрузку в памяти,
/// позволяет управлять ошибками хранилища и списком уже принятых частей.
/// </summary>
internal sealed class InMemoryMediaStorage : IMediaStorage
{
    private readonly Dictionary<string, byte[]> _objects = new();
    private readonly Dictionary<string, long> _objectSizes = new();
    private readonly Dictionary<string, string?> _contentTypes = new();
    private readonly Dictionary<string, UploadState> _uploads = new();
    private int _uploadCounter;

    public HashSet<string> AbortedUploadIds { get; } = new();
    public List<string> CompletedKeys { get; } = new();
    public List<(string Key, TimeSpan ExpiresIn)> ReadUrlRequests { get; } = new();
    public int InitiateCalls { get; private set; }
    public int PresignedUrlCalls { get; private set; }
    public int CompleteCalls { get; private set; }
    public int ReadUrlCalls { get; private set; }

    public IReadOnlyDictionary<string, byte[]> Objects => _objects;

    public bool Contains(string key) => _objects.ContainsKey(key) || _objectSizes.ContainsKey(key);

    public byte[]? GetObject(string key) => _objects.TryGetValue(key, out var bytes) ? bytes : null;

    public string? GetContentType(string key) =>
        _contentTypes.TryGetValue(key, out var contentType) ? contentType : null;

    public MediaStorageException? SaveError { get; set; }
    public MediaStorageException? InitiateError { get; set; }
    public MediaStorageException? PartUrlError { get; set; }
    public MediaStorageException? ListError { get; set; }
    public MediaStorageException? CompleteError { get; set; }
    public MediaStorageException? AbortError { get; set; }
    public MediaStorageException? ReadUrlError { get; set; }
    public MediaStorageException? DeleteError { get; set; }
    public bool SupportsPartUrls { get; set; } = true;
    public bool SupportsReadUrls { get; set; } = true;

    // Управляемые задержки для воспроизведения гонок Complete/Cancel.
    public TaskCompletionSource ListPartsStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public TaskCompletionSource? ListPartsGate { get; set; }
    public TaskCompletionSource CompleteStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public TaskCompletionSource? CompleteGate { get; set; }

    public void AddPart(string uploadId, int partNumber, long size)
    {
        _uploads[uploadId].Parts[partNumber] = size;
    }

    public Task SaveAsync(string key, Stream content, string? contentType = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (SaveError != null) throw SaveError;
        using var buffer = new MemoryStream();
        content.CopyTo(buffer);
        _objects[key] = buffer.ToArray();
        _objectSizes[key] = buffer.Length;
        _contentTypes[key] = contentType;
        return Task.CompletedTask;
    }

    public Task<MediaFile?> OpenReadAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var contentType = _contentTypes.TryGetValue(key, out var stored) && stored != null
            ? stored
            : "application/octet-stream";

        if (_objects.TryGetValue(key, out var bytes))
        {
            return Task.FromResult<MediaFile?>(new MediaFile(new MemoryStream(bytes), contentType, bytes.Length));
        }

        if (_objectSizes.TryGetValue(key, out var size))
        {
            return Task.FromResult<MediaFile?>(new MediaFile(new MemoryStream(), contentType, size));
        }

        return Task.FromResult<MediaFile?>(null);
    }

    public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_objects.ContainsKey(key) || _objectSizes.ContainsKey(key));
    }

    public Task DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (DeleteError != null) throw DeleteError;
        _objects.Remove(key);
        _objectSizes.Remove(key);
        _contentTypes.Remove(key);
        return Task.CompletedTask;
    }

    public Task<MediaReadUrl?> GetReadUrlAsync(string key, TimeSpan expiresIn, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ReadUrlCalls++;
        ReadUrlRequests.Add((key, expiresIn));

        if (ReadUrlError != null)
        {
            throw ReadUrlError;
        }

        if (!SupportsReadUrls)
        {
            return Task.FromResult<MediaReadUrl?>(null);
        }

        var expiresAt = DateTimeOffset.UtcNow.Add(expiresIn);
        var url = new Uri(
            $"https://storage.test/{key}?X-Amz-Expires={(int)Math.Ceiling(expiresIn.TotalSeconds)}&X-Amz-Signature=test");
        return Task.FromResult<MediaReadUrl?>(new MediaReadUrl(url, expiresAt));
    }

    public Task<string> InitiateMultipartUploadAsync(
        string key,
        string? contentType = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        InitiateCalls++;

        if (InitiateError != null)
        {
            throw InitiateError;
        }

        var uploadId = $"upload-{++_uploadCounter}";
        _uploads[uploadId] = new UploadState { Key = key, ContentType = contentType };
        return Task.FromResult(uploadId);
    }

    public Task<MediaUploadPartUrl?> GetUploadPartUrlAsync(
        string key,
        string uploadId,
        int partNumber,
        TimeSpan expiresIn,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        PresignedUrlCalls++;

        if (PartUrlError != null)
        {
            throw PartUrlError;
        }

        if (!SupportsPartUrls)
        {
            return Task.FromResult<MediaUploadPartUrl?>(null);
        }

        if (!_uploads.TryGetValue(uploadId, out var upload) || upload.Completed)
        {
            throw new MediaStorageException("Multipart upload was not found.", isUploadNotFound: true);
        }

        var expiresAt = DateTimeOffset.UtcNow.Add(expiresIn);
        var url = new Uri($"https://storage.test/{key}?uploadId={uploadId}&partNumber={partNumber}");
        return Task.FromResult<MediaUploadPartUrl?>(new MediaUploadPartUrl(url, expiresAt));
    }

    public async Task<IReadOnlyList<MediaUploadedPart>> ListUploadedPartsAsync(
        string key,
        string uploadId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (ListError != null)
        {
            throw ListError;
        }

        if (!_uploads.TryGetValue(uploadId, out var upload) || upload.Completed)
        {
            throw new MediaStorageException("Multipart upload was not found.", isUploadNotFound: true);
        }

        IReadOnlyList<MediaUploadedPart> parts = upload.Parts
            .OrderBy(pair => pair.Key)
            .Select(pair => new MediaUploadedPart(pair.Key, $"\"etag-{pair.Key}\"", pair.Value))
            .ToList();

        ListPartsStarted.TrySetResult();
        if (ListPartsGate != null)
        {
            await ListPartsGate.Task.WaitAsync(cancellationToken);
        }

        return parts;
    }

    public async Task<MediaCompletedUpload> CompleteMultipartUploadAsync(
        string key,
        string uploadId,
        IReadOnlyList<MediaUploadedPart> parts,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        CompleteCalls++;

        CompleteStarted.TrySetResult();
        if (CompleteGate != null)
        {
            await CompleteGate.Task.WaitAsync(cancellationToken);
        }

        if (CompleteError != null)
        {
            throw CompleteError;
        }

        if (!_uploads.TryGetValue(uploadId, out var upload) || upload.Completed)
        {
            throw new MediaStorageException("Multipart upload was not found.", isUploadNotFound: true);
        }

        var totalSize = parts.Sum(part => part.Size);
        _objectSizes[key] = totalSize;
        upload.Completed = true;
        CompletedKeys.Add(key);
        return new MediaCompletedUpload("\"final-etag\"", totalSize);
    }

    public Task AbortMultipartUploadAsync(string key, string uploadId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (AbortError != null)
        {
            throw AbortError;
        }

        _uploads.Remove(uploadId);
        AbortedUploadIds.Add(uploadId);
        return Task.CompletedTask;
    }

    private sealed class UploadState
    {
        public string Key { get; init; } = string.Empty;
        public string? ContentType { get; init; }
        public Dictionary<int, long> Parts { get; } = new();
        public bool Completed { get; set; }
    }
}
