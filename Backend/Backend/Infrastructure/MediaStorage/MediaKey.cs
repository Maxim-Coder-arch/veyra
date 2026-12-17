namespace Backend.Infrastructure.MediaStorage;

internal static class MediaKey
{
    /// <summary>
    /// Приводит ключ к относительному пути с разделителем '/' и отклоняет ключи,
    /// которые могут выйти за пределы хранилища или указывают на абсолютный путь.
    /// </summary>
    public static string Normalize(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ArgumentException("Media key must not be empty.", nameof(key));
        }

        if (key.Any(char.IsControl))
        {
            throw new ArgumentException("Media key contains invalid characters.", nameof(key));
        }

        var segments = key.Replace('\\', '/').Split('/');
        foreach (var segment in segments)
        {
            if (segment.Length == 0 || segment == "." || segment == ".." || segment.Contains(':'))
            {
                throw new ArgumentException("Media key must be a relative path without empty, '.' or '..' segments.", nameof(key));
            }
        }

        return string.Join('/', segments);
    }
}
