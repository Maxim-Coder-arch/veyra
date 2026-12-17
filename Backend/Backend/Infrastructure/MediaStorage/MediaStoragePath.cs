namespace Backend.Infrastructure.MediaStorage;

internal static class MediaStoragePath
{
    /// <summary>
    /// Разрешает корневой каталог локального хранилища. Относительный путь считается
    /// от каталога приложения, чтобы файлы не попадали в исходники проекта.
    /// </summary>
    public static string ResolveRoot(string rootPath)
    {
        if (string.IsNullOrWhiteSpace(rootPath))
        {
            throw new InvalidOperationException(
                "MediaStorage:Local:RootPath is not configured. Set the MediaStorage__Local__RootPath environment variable or configure it in appsettings.json.");
        }

        if (rootPath.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
        {
            throw new InvalidOperationException("MediaStorage:Local:RootPath is not a valid path.");
        }

        string fullPath;
        try
        {
            fullPath = Path.GetFullPath(rootPath, AppContext.BaseDirectory);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            throw new InvalidOperationException("MediaStorage:Local:RootPath is not a valid path.", ex);
        }

        if (File.Exists(fullPath))
        {
            throw new InvalidOperationException(
                "MediaStorage:Local:RootPath points to an existing file instead of a directory.");
        }

        return Path.TrimEndingDirectorySeparator(fullPath);
    }
}
