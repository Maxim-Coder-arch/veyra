using Microsoft.AspNetCore.StaticFiles;

namespace Backend.Infrastructure.MediaStorage;

internal static class MediaContentType
{
    private static readonly FileExtensionContentTypeProvider ContentTypes = new();

    public const string Default = "application/octet-stream";

    public static string Resolve(string? contentType, string key)
    {
        if (!string.IsNullOrWhiteSpace(contentType))
        {
            return contentType.Trim();
        }

        return ContentTypes.TryGetContentType(key, out var detected)
            ? detected
            : Default;
    }
}
