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
        EnsureNoReparsePoints(_rootPath, targetPath);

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
        return ResolveUnderRoot(_rootPath, relativePath, key);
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
