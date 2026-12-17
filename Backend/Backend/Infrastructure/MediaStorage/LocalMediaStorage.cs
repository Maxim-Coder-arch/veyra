using System.Text;
using Backend.Application.Interfaces;

namespace Backend.Infrastructure.MediaStorage;

public class LocalMediaStorage : IMediaStorage
{
    private const string MetadataDirectoryName = ".meta";
    private const string MetadataExtension = ".contenttype";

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

    public Task<bool> DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var path = ResolvePath(key);
        var metadataPath = ResolveMetadataPath(key);

        var deleted = false;
        if (File.Exists(path))
        {
            File.Delete(path);
            deleted = true;
        }

        if (File.Exists(metadataPath))
        {
            File.Delete(metadataPath);
        }

        return Task.FromResult(deleted);
    }

    public Task<MediaReadUrl?> GetReadUrlAsync(string key, TimeSpan expiresIn, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Локальное хранилище не отдаёт временные HTTP-ссылки: файл читается через OpenReadAsync.
        ResolvePath(key);
        return Task.FromResult<MediaReadUrl?>(null);
    }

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
