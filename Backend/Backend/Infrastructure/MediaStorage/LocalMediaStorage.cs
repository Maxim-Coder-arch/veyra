using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Backend.Application.Interfaces;

namespace Backend.Infrastructure.MediaStorage;

public class LocalMediaStorage : IMediaStorage
{
    private const string MetadataDirectoryName = ".meta";
    private const string MetadataExtension = ".contenttype";
    private const string UploadsDirectoryName = ".uploads";
    private const string UploadMetadataFileName = "upload.json";
    private const string PartFileExtension = ".part";
    private const int MaxPartNumber = 10000;

    private readonly string _rootPath;
    private readonly string _metadataRootPath;

    public LocalMediaStorage(LocalMediaStorageSettings settings)
    {
        _rootPath = MediaStoragePath.ResolveRoot(settings.RootPath);
        _metadataRootPath = Path.Combine(_rootPath, MetadataDirectoryName);
    }

    public async Task SaveAsync(
        string key,
        Stream content,
        string? contentType = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);
        cancellationToken.ThrowIfCancellationRequested();

        var targetPath = ResolvePath(key);
        var metadataPath = ResolveMetadataPath(key);
        var resolvedContentType = MediaContentType.Resolve(contentType, key);

        Directory.CreateDirectory(Path.GetDirectoryName(targetPath)!);
        Directory.CreateDirectory(Path.GetDirectoryName(metadataPath)!);
        EnsureNoReparsePoints(_rootPath, targetPath);
        EnsureNoReparsePoints(_rootPath, metadataPath);

        await WriteAtomicallyAsync(
            targetPath,
            (file, token) => content.CopyToAsync(file, token),
            cancellationToken);

        await WriteAtomicallyAsync(
            metadataPath,
            (file, token) => file.WriteAsync(Encoding.UTF8.GetBytes(resolvedContentType), token).AsTask(),
            cancellationToken);
    }

    public Task<MediaFile?> OpenReadAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var path = ResolvePath(key);
        if (!File.Exists(path))
        {
            return Task.FromResult<MediaFile?>(null);
        }

        var contentType = ReadContentType(key);
        try
        {
            var stream = new FileStream(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read | FileShare.Delete,
                bufferSize: 81920,
                FileOptions.Asynchronous | FileOptions.SequentialScan);

            return Task.FromResult<MediaFile?>(new MediaFile(stream, contentType, stream.Length));
        }
        catch (FileNotFoundException)
        {
            return Task.FromResult<MediaFile?>(null);
        }
        catch (DirectoryNotFoundException)
        {
            return Task.FromResult<MediaFile?>(null);
        }
    }

    public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(File.Exists(ResolvePath(key)));
    }

    public Task DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var path = ResolvePath(key);
        var metadataPath = ResolveMetadataPath(key);

        if (File.Exists(path))
        {
            File.Delete(path);
        }

        if (File.Exists(metadataPath))
        {
            File.Delete(metadataPath);
        }

        return Task.CompletedTask;
    }

    public Task<MediaReadUrl?> GetReadUrlAsync(string key, TimeSpan expiresIn, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Локальное хранилище не отдаёт временные HTTP-ссылки: файл читается через OpenReadAsync.
        ResolvePath(key);
        return Task.FromResult<MediaReadUrl?>(null);
    }

    public async Task<string> InitiateMultipartUploadAsync(
        string key,
        string? contentType = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var normalizedKey = MediaKey.Normalize(key);
        var resolvedContentType = MediaContentType.Resolve(contentType, normalizedKey);

        var uploadId = Guid.NewGuid().ToString("N");
        var directory = ResolveUploadDirectory(uploadId);
        EnsureNoReparsePoints(_rootPath, directory);
        Directory.CreateDirectory(directory);

        var metadata = new UploadMetadata(normalizedKey, resolvedContentType);
        await WriteAtomicallyAsync(
            Path.Combine(directory, UploadMetadataFileName),
            (file, token) => file.WriteAsync(
                Encoding.UTF8.GetBytes(JsonSerializer.Serialize(metadata)),
                token).AsTask(),
            cancellationToken);

        return uploadId;
    }

    public Task<MediaUploadPartUrl?> GetUploadPartUrlAsync(
        string key,
        string uploadId,
        int partNumber,
        TimeSpan expiresIn,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        MediaKey.Normalize(key);
        ResolveUploadDirectory(uploadId);

        if (partNumber < 1 || partNumber > MaxPartNumber)
        {
            throw new ArgumentOutOfRangeException(
                nameof(partNumber),
                $"Part number must be between 1 and {MaxPartNumber}.");
        }

        if (expiresIn <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(expiresIn), "Signed upload URL lifetime must be positive.");
        }

        // Локальное хранилище не отдаёт временные HTTP-ссылки на загрузку частей.
        return Task.FromResult<MediaUploadPartUrl?>(null);
    }

    public async Task<IReadOnlyList<MediaUploadedPart>> ListUploadedPartsAsync(
        string key,
        string uploadId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        MediaKey.Normalize(key);
        var directory = ResolveUploadDirectory(uploadId);
        if (!Directory.Exists(directory))
        {
            throw new MediaStorageException("Multipart upload was not found in local storage.", isUploadNotFound: true);
        }

        var parts = new List<MediaUploadedPart>();
        foreach (var file in Directory.EnumerateFiles(directory, "*" + PartFileExtension))
        {
            var name = Path.GetFileNameWithoutExtension(file);
            if (!int.TryParse(name, NumberStyles.None, CultureInfo.InvariantCulture, out var partNumber) ||
                partNumber < 1 || partNumber > MaxPartNumber)
            {
                continue;
            }

            try
            {
                var info = new FileInfo(file);
                if (!info.Exists)
                {
                    continue;
                }

                await using var stream = new FileStream(
                    file,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.Read | FileShare.Delete,
                    bufferSize: 81920,
                    FileOptions.Asynchronous | FileOptions.SequentialScan);
                var hash = Convert.ToHexString(await SHA256.HashDataAsync(stream, cancellationToken));
                parts.Add(new MediaUploadedPart(partNumber, $"\"{hash}\"", info.Length));
            }
            catch (FileNotFoundException)
            {
                // Часть могли удалить параллельно (прерывание загрузки).
            }
            catch (DirectoryNotFoundException)
            {
                throw new MediaStorageException("Multipart upload was not found in local storage.", isUploadNotFound: true);
            }
        }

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
        var directory = ResolveUploadDirectory(uploadId);
        if (!Directory.Exists(directory))
        {
            throw new MediaStorageException("Multipart upload was not found in local storage.", isUploadNotFound: true);
        }

        if (parts.Count == 0)
        {
            throw new ArgumentException("At least one part is required to complete a multipart upload.", nameof(parts));
        }

        var metadata = ReadUploadMetadata(directory);
        if (metadata == null)
        {
            throw new MediaStorageException("Multipart upload was not found in local storage.", isUploadNotFound: true);
        }

        var targetPath = ResolvePath(normalizedKey);
        var metadataPath = ResolveMetadataPath(normalizedKey);
        Directory.CreateDirectory(Path.GetDirectoryName(targetPath)!);
        Directory.CreateDirectory(Path.GetDirectoryName(metadataPath)!);
        EnsureNoReparsePoints(_rootPath, targetPath);
        EnsureNoReparsePoints(_rootPath, metadataPath);

        var orderedParts = parts.OrderBy(part => part.PartNumber).ToList();
        long totalSize = 0;

        await WriteAtomicallyAsync(
            targetPath,
            async (file, token) =>
            {
                foreach (var part in orderedParts)
                {
                    var partPath = Path.Combine(directory, part.PartNumber.ToString(CultureInfo.InvariantCulture) + PartFileExtension);
                    if (!File.Exists(partPath))
                    {
                        throw new MediaStorageException(
                            $"Part {part.PartNumber} was not found in local storage.",
                            isUploadNotFound: true);
                    }

                    await using var partStream = new FileStream(
                        partPath,
                        FileMode.Open,
                        FileAccess.Read,
                        FileShare.Read | FileShare.Delete,
                        bufferSize: 81920,
                        FileOptions.Asynchronous | FileOptions.SequentialScan);
                    totalSize += partStream.Length;
                    await partStream.CopyToAsync(file, token);
                }
            },
            cancellationToken);

        await WriteAtomicallyAsync(
            metadataPath,
            (file, token) => file.WriteAsync(Encoding.UTF8.GetBytes(metadata.ContentType), token).AsTask(),
            cancellationToken);

        TryDeleteDirectory(directory);

        return new MediaCompletedUpload(null, totalSize);
    }

    public Task AbortMultipartUploadAsync(
        string key,
        string uploadId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        MediaKey.Normalize(key);
        var directory = ResolveUploadDirectory(uploadId);
        TryDeleteDirectory(directory);
        return Task.CompletedTask;
    }

    private string ResolveUploadDirectory(string uploadId)
    {
        if (string.IsNullOrWhiteSpace(uploadId) || !Guid.TryParseExact(uploadId, "N", out _))
        {
            throw new ArgumentException("Multipart upload identifier is invalid.", nameof(uploadId));
        }

        var directory = Path.Combine(_rootPath, UploadsDirectoryName, uploadId);
        EnsureNoReparsePoints(_rootPath, directory);
        return directory;
    }

    private static UploadMetadata? ReadUploadMetadata(string directory)
    {
        var metadataPath = Path.Combine(directory, UploadMetadataFileName);
        if (!File.Exists(metadataPath))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<UploadMetadata>(File.ReadAllText(metadataPath, Encoding.UTF8));
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static void TryDeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
        }
        catch (IOException)
        {
            // Очистка каталога загрузки не должна скрывать исходную ошибку.
        }
        catch (UnauthorizedAccessException)
        {
            // Очистка каталога загрузки не должна скрывать исходную ошибку.
        }
    }

    private sealed record UploadMetadata(string Key, string ContentType);

    private string ReadContentType(string key)
    {
        var metadataPath = ResolveMetadataPath(key);
        if (File.Exists(metadataPath))
        {
            var stored = File.ReadAllText(metadataPath, Encoding.UTF8).Trim();
            if (stored.Length > 0)
            {
                return stored;
            }
        }

        return MediaContentType.Resolve(null, key);
    }

    private string ResolvePath(string key)
    {
        var normalized = MediaKey.Normalize(key);
        var firstSegment = normalized.Split('/')[0];
        if (firstSegment.Equals(MetadataDirectoryName, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                $"Media key must not use reserved directory '{MetadataDirectoryName}'.",
                nameof(key));
        }

        var relativePath = normalized.Replace('/', Path.DirectorySeparatorChar);
        return ResolveUnderRoot(_rootPath, relativePath, key);
    }

    private string ResolveMetadataPath(string key)
    {
        var normalized = MediaKey.Normalize(key);
        EnsureNoReparsePoints(_rootPath, _metadataRootPath);

        var relativePath = (normalized + MetadataExtension).Replace('/', Path.DirectorySeparatorChar);
        return ResolveUnderRoot(_metadataRootPath, relativePath, key);
    }

    private static string ResolveUnderRoot(string rootPath, string relativePath, string key)
    {
        var fullPath = Path.GetFullPath(Path.Combine(rootPath, relativePath));

        var relativeToRoot = Path.GetRelativePath(rootPath, fullPath);
        if (relativeToRoot == ".." ||
            relativeToRoot.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal) ||
            relativeToRoot.StartsWith(".." + Path.AltDirectorySeparatorChar, StringComparison.Ordinal) ||
            Path.IsPathRooted(relativeToRoot))
        {
            throw new ArgumentException("Media key resolves outside the storage root.", nameof(key));
        }

        EnsureNoReparsePoints(rootPath, fullPath);
        return fullPath;
    }

    /// <summary>
    /// Отклоняет пути, в которых существующий компонент является символической ссылкой
    /// или точкой монтирования: иначе файл можно прочитать или записать за пределы корня.
    /// </summary>
    private static void EnsureNoReparsePoints(string rootPath, string fullPath)
    {
        var relativePath = Path.GetRelativePath(rootPath, fullPath);
        if (relativePath == ".")
        {
            return;
        }

        var current = rootPath;
        foreach (var segment in relativePath.Split(
                     new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
                     StringSplitOptions.RemoveEmptyEntries))
        {
            current = Path.Combine(current, segment);

            FileAttributes attributes;
            try
            {
                attributes = File.GetAttributes(current);
            }
            catch (FileNotFoundException)
            {
                break;
            }
            catch (DirectoryNotFoundException)
            {
                break;
            }

            if ((attributes & FileAttributes.ReparsePoint) != 0)
            {
                throw new InvalidOperationException(
                    "Media path contains a symbolic link or reparse point and cannot be accessed.");
            }
        }
    }

    private static async Task WriteAtomicallyAsync(
        string targetPath,
        Func<Stream, CancellationToken, Task> write,
        CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(targetPath)!;

        // Пишем во временный файл рядом с целевым и только затем переименовываем,
        // чтобы при ошибке или отмене не оставить частично записанный объект.
        var tempPath = Path.Combine(directory, $".{Path.GetFileName(targetPath)}.{Guid.NewGuid():N}.tmp");
        try
        {
            await using (var file = new FileStream(
                             tempPath,
                             FileMode.CreateNew,
                             FileAccess.Write,
                             FileShare.None,
                             bufferSize: 81920,
                             FileOptions.Asynchronous | FileOptions.SequentialScan))
            {
                await write(file, cancellationToken);
                await file.FlushAsync(cancellationToken);
            }

            File.Move(tempPath, targetPath, overwrite: true);
        }
        catch
        {
            TryDelete(tempPath);
            throw;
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
            // Очистка временного файла не должна скрывать исходную ошибку записи.
        }
        catch (UnauthorizedAccessException)
        {
            // Очистка временного файла не должна скрывать исходную ошибку записи.
        }
    }
}
