using System.Text.Json;
using System.Text.Json.Serialization;

namespace BackendSeeder;

public static class ManifestJson
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    public static async Task<T> ReadAsync<T>(string path, CancellationToken cancellationToken = default)
    {
        await using var stream = File.OpenRead(path);
        var value = await JsonSerializer.DeserializeAsync<T>(stream, Options, cancellationToken);
        return value ?? throw new InvalidDataException($"Пустой JSON: {path}");
    }
}

public sealed class CreatorsManifest
{
    public int ManifestVersion { get; set; }
    public string BatchId { get; set; } = string.Empty;
    public DateTimeOffset GeneratedAt { get; set; }
    public List<CreatorEntry> Creators { get; set; } = new();
}

public sealed class CreatorEntry
{
    public string Id { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public string? BannerUrl { get; set; }
}

public sealed class VideosManifest
{
    public int ManifestVersion { get; set; }
    public string BatchId { get; set; } = string.Empty;
    public DateTimeOffset GeneratedAt { get; set; }
    public List<VideoEntry> Videos { get; set; } = new();
}

public sealed class VideoEntry
{
    public string Id { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string AuthorId { get; set; } = string.Empty;
    public string File { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public VideoMetadata Metadata { get; set; } = new();
    public VideoSource Source { get; set; } = new();
}

public sealed class VideoMetadata
{
    public double DurationSeconds { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public string Orientation { get; set; } = string.Empty;
    public string Format { get; set; } = string.Empty;
    public string VideoCodec { get; set; } = string.Empty;
    public string? AudioCodec { get; set; }
    public bool HasAudio { get; set; }
    public double? Fps { get; set; }
    public long SizeBytes { get; set; }
}

public sealed class VideoSource
{
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("page_url")]
    public string PageUrl { get; set; } = string.Empty;

    [JsonPropertyName("download_url")]
    public string DownloadUrl { get; set; } = string.Empty;

    public string Author { get; set; } = string.Empty;
    public string License { get; set; } = string.Empty;

    [JsonPropertyName("license_url")]
    public string LicenseUrl { get; set; } = string.Empty;

    public string Attribution { get; set; } = string.Empty;
}

public sealed class SeedBatchManifest
{
    public int ManifestVersion { get; set; }
    public string BatchId { get; set; } = string.Empty;
    public DateTimeOffset GeneratedAt { get; set; }
    public SeedBatchCounts Counts { get; set; } = new();
    public long TotalSizeBytes { get; set; }
    public Dictionary<string, int> Categories { get; set; } = new();
    public SeedBatchFiles Files { get; set; } = new();
}

public sealed class SeedBatchCounts
{
    public int Creators { get; set; }
    public int RegularVideos { get; set; }
    public int Shorts { get; set; }
    public int TotalVideos { get; set; }
}

public sealed class SeedBatchFiles
{
    public string Creators { get; set; } = string.Empty;
    public string Videos { get; set; } = string.Empty;
}

public sealed class LoadedManifests
{
    public required CreatorsManifest Creators { get; init; }
    public required VideosManifest Videos { get; init; }
    public required SeedBatchManifest Batch { get; init; }
}
