using Backend.Application.Interfaces;
using Microsoft.AspNetCore.StaticFiles;

namespace Backend.Infrastructure.MediaStorage;

public class LocalMediaStorage : IMediaStorage
{
    private static readonly FileExtensionContentTypeProvider ContentTypes = new();
    private readonly string _rootPath;

    public LocalMediaStorage(LocalMediaStorageSettings settings)
    {
        _rootPath = MediaStoragePath.ResolveRoot(settings.RootPath);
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
        var directory = Path.GetDirectoryName(targetPath)!;
        Directory.CreateDirectory(directory);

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
                await content.CopyToAsync(file, cancellationToken);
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

    public Task<MediaFile?> OpenReadAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var path = ResolvePath(key);
        if (!File.Exists(path))
        {
            return Task.FromResult<MediaFile?>(null);
        }

        try
        {
            var stream = new FileStream(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read | FileShare.Delete,
                bufferSize: 81920,
                FileOptions.Asynchronous | FileOptions.SequentialScan);

            var contentType = ContentTypes.TryGetContentType(path, out var detected)
                ? detected
                : "application/octet-stream";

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

    public Task<bool> DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var path = ResolvePath(key);
        if (!File.Exists(path))
        {
            return Task.FromResult(false);
        }

        File.Delete(path);
        return Task.FromResult(true);
    }

    public Task<MediaReadUrl?> GetReadUrlAsync(string key, TimeSpan expiresIn, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Локальное хранилище не отдаёт временные HTTP-ссылки: файл читается через OpenReadAsync.
        ResolvePath(key);
        return Task.FromResult<MediaReadUrl?>(null);
    }

    private string ResolvePath(string key)
    {
        var normalized = MediaKey.Normalize(key);
        var relativePath = normalized.Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.GetFullPath(Path.Combine(_rootPath, relativePath));

        var comparison = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;
        var rootWithSeparator = _rootPath + Path.DirectorySeparatorChar;

        if (!fullPath.StartsWith(rootWithSeparator, comparison))
        {
            throw new ArgumentException("Media key resolves outside the storage root.", nameof(key));
        }

        return fullPath;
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
