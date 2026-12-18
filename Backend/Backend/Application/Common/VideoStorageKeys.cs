namespace Backend.Application.Common;

public static class VideoStorageKeys
{
    public static string Source(Guid videoId) => $"videos/{videoId}/source/original";

    public static string HlsRoot(Guid videoId) => $"videos/{videoId}/hls";

    public static string MasterPlaylist(Guid videoId) => $"{HlsRoot(videoId)}/master.m3u8";

    public static string VariantDirectory(Guid videoId, string quality) =>
        $"{HlsRoot(videoId)}/{quality}";

    public static string VariantPlaylist(Guid videoId, string quality) =>
        $"{VariantDirectory(videoId, quality)}/playlist.m3u8";

    public static string Thumbnail(Guid videoId) => $"videos/{videoId}/thumbnails/first-frame.jpg";
}
