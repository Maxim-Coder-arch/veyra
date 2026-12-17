namespace Backend.Infrastructure.MediaStorage;

internal static class MediaStoragePath
{
    /// <summary>
    /// Разрешает корневой каталог локального хранилища. Абсолютный путь используется как есть,
    /// относительный разрешается от корня репозитория (или от текущего каталога вне репозитория).
    /// </summary>
    public static string ResolveRoot(string rootPath)
    {
        if (string.IsNullOrWhiteSpace(rootPath))
        {
            throw new InvalidOperationException(
                "MediaStorage:Local:RootPath is not configured. Set it with user secrets " +
                "(dotnet user-secrets set \"MediaStorage:Local:RootPath\" \"<path>\") " +
                "or the MediaStorage__Local__RootPath environment variable.");
        }

        if (rootPath.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
        {
            throw new InvalidOperationException("MediaStorage:Local:RootPath is not a valid path.");
        }

        string fullPath;
        try
        {
            var basePath = Path.IsPathRooted(rootPath)
                ? null
                : FindRepositoryRoot() ?? Directory.GetCurrentDirectory();
            fullPath = basePath is null
                ? Path.GetFullPath(rootPath)
                : Path.GetFullPath(rootPath, basePath);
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

    private static string? FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (directory is not null)
        {
            var gitPath = Path.Combine(directory.FullName, ".git");
            if (Directory.Exists(gitPath) || File.Exists(gitPath))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        return null;
    }
}
