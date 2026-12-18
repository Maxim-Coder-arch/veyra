namespace Backend.Application.Interfaces;

public sealed record VideoProbeResult(int Width, int Height, int DurationSeconds);

public sealed record VideoVariantResult(
    string Name,
    int Width,
    int Height,
    int BitrateKbps,
    string PlaylistRelativePath,
    IReadOnlyList<string> Files,
    long FileSizeBytes);

public sealed record VideoProcessingResult(
    VideoProbeResult Source,
    string ThumbnailRelativePath,
    IReadOnlyList<VideoVariantResult> Variants,
    IReadOnlyList<string> Files);

/// <summary>
/// Обрабатывает исходный видеофайл: извлекает параметры, транскодирует HLS-варианты и создаёт обложку.
/// Пути в результате задаются относительно выходного каталога обработки.
/// </summary>
public interface IVideoProcessor
{
    Task<VideoProcessingResult> ProcessAsync(
        string inputPath,
        string outputDirectory,
        CancellationToken cancellationToken = default);
}
