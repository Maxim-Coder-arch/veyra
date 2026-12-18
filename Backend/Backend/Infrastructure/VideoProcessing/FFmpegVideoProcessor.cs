using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Backend.Application.Common;
using Backend.Application.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Backend.Infrastructure.VideoProcessing;

/// <summary>
/// Реализация обработки видео через ffprobe/ffmpeg: H.264/AAC, HLS-сегменты по 6 секунд,
/// master-плейлист, варианты 720p/480p без апскейла и обложка из первого кадра.
/// </summary>
public sealed class FFmpegVideoProcessor : IVideoProcessor
{
    private const int HlsSegmentSeconds = 6;

    private readonly VideoProcessingSettings _settings;
    private readonly ILogger<FFmpegVideoProcessor> _logger;

    public FFmpegVideoProcessor(
        IOptions<VideoProcessingSettings> settings,
        ILogger<FFmpegVideoProcessor> logger)
    {
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<VideoProcessingResult> ProcessAsync(
        string inputPath,
        string outputDirectory,
        CancellationToken cancellationToken = default)
    {
        var source = await ProbeAsync(inputPath, cancellationToken);
        var plans = VideoTranscodingPlan.Create(source.Width, source.Height);

        var hlsRoot = Path.Combine(outputDirectory, "hls");
        var thumbnailsRoot = Path.Combine(outputDirectory, "thumbnails");
        Directory.CreateDirectory(hlsRoot);
        Directory.CreateDirectory(thumbnailsRoot);

        var variants = new List<VideoVariantResult>();
        var files = new List<string>();

        foreach (var plan in plans)
        {
            var relativeDirectory = $"hls/{plan.Name}";
            var variantDirectory = Path.Combine(hlsRoot, plan.Name);
            Directory.CreateDirectory(variantDirectory);

            var playlistPath = Path.Combine(variantDirectory, "playlist.m3u8");
            var segmentPattern = Path.Combine(variantDirectory, "segment_%03d.ts");

            var arguments = new List<string>
            {
                "-y",
                "-hide_banner",
                "-loglevel", "error",
                "-i", inputPath,
                "-vf", $"scale={plan.Width}:{plan.Height}",
                "-c:v", "libx264",
                "-preset", "veryfast",
                "-profile:v", "main",
                "-pix_fmt", "yuv420p",
                "-b:v", $"{plan.BitrateKbps}k",
                "-maxrate", $"{plan.BitrateKbps * 3 / 2}k",
                "-bufsize", $"{plan.BitrateKbps * 2}k",
                "-force_key_frames", $"expr:gte(t,n_forced*{HlsSegmentSeconds})",
                "-c:a", "aac",
                "-b:a", $"{VideoTranscodingPlan.AudioBitrateKbps}k",
                "-hls_time", HlsSegmentSeconds.ToString(CultureInfo.InvariantCulture),
                "-hls_playlist_type", "vod",
                "-hls_flags", "independent_segments",
                "-hls_segment_filename", segmentPattern,
                playlistPath
            };

            await RunProcessAsync(_settings.FFmpegPath, arguments, cancellationToken);

            if (!File.Exists(playlistPath))
            {
                throw new VideoProcessingException($"FFmpeg не создал плейлист варианта {plan.Name}.");
            }

            var segmentFiles = Directory
                .GetFiles(variantDirectory, "segment_*.ts")
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToList();

            if (segmentFiles.Count == 0)
            {
                throw new VideoProcessingException($"FFmpeg не создал сегменты варианта {plan.Name}.");
            }

            var variantFiles = new List<string> { $"{relativeDirectory}/playlist.m3u8" };
            long fileSizeBytes = new FileInfo(playlistPath).Length;

            foreach (var segmentFile in segmentFiles)
            {
                variantFiles.Add($"{relativeDirectory}/{Path.GetFileName(segmentFile)}");
                fileSizeBytes += new FileInfo(segmentFile).Length;
            }

            variants.Add(new VideoVariantResult(
                plan.Name,
                plan.Width,
                plan.Height,
                plan.BitrateKbps,
                $"{relativeDirectory}/playlist.m3u8",
                variantFiles,
                fileSizeBytes));

            files.AddRange(variantFiles);
        }

        var masterPath = Path.Combine(hlsRoot, "master.m3u8");
        var master = new StringBuilder();
        master.Append("#EXTM3U\n");
        master.Append("#EXT-X-VERSION:3\n");
        foreach (var variant in variants)
        {
            var bandwidth = (variant.BitrateKbps + VideoTranscodingPlan.AudioBitrateKbps) * 1000;
            master.Append($"#EXT-X-STREAM-INF:BANDWIDTH={bandwidth},RESOLUTION={variant.Width}x{variant.Height}\n");
            master.Append($"{variant.Name}/playlist.m3u8\n");
        }

        await File.WriteAllTextAsync(
            masterPath,
            master.ToString(),
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            cancellationToken);
        files.Add("hls/master.m3u8");

        var thumbnailPath = Path.Combine(thumbnailsRoot, "first-frame.jpg");
        await RunProcessAsync(
            _settings.FFmpegPath,
            new[]
            {
                "-y",
                "-hide_banner",
                "-loglevel", "error",
                "-i", inputPath,
                "-frames:v", "1",
                "-q:v", "2",
                thumbnailPath
            },
            cancellationToken);

        if (!File.Exists(thumbnailPath))
        {
            throw new VideoProcessingException("FFmpeg не создал обложку из первого кадра.");
        }

        files.Add("thumbnails/first-frame.jpg");

        return new VideoProcessingResult(
            source,
            "thumbnails/first-frame.jpg",
            variants,
            files.Distinct(StringComparer.Ordinal).ToList());
    }

    private async Task<VideoProbeResult> ProbeAsync(string inputPath, CancellationToken cancellationToken)
    {
        var arguments = new[]
        {
            "-v", "error",
            "-print_format", "json",
            "-show_entries", "format=duration:stream=codec_type,width,height,duration:stream_tags=rotate:stream_side_data=rotation",
            "-select_streams", "v:0",
            inputPath
        };

        var output = await RunProcessAsync(_settings.FFprobePath, arguments, cancellationToken);
        return ParseProbeOutput(output);
    }

    internal static VideoProbeResult ParseProbeOutput(string output)
    {
        try
        {
            using var document = JsonDocument.Parse(output);
            var root = document.RootElement;

            var width = 0;
            var height = 0;
            var rotation = 0;
            double? streamDuration = null;

            if (root.TryGetProperty("streams", out var streams) &&
                streams.ValueKind == JsonValueKind.Array &&
                streams.GetArrayLength() > 0)
            {
                var stream = streams[0];
                if (stream.TryGetProperty("width", out var widthElement) &&
                    widthElement.TryGetInt32(out var parsedWidth))
                {
                    width = parsedWidth;
                }

                if (stream.TryGetProperty("height", out var heightElement) &&
                    heightElement.TryGetInt32(out var parsedHeight))
                {
                    height = parsedHeight;
                }

                rotation = ReadRotation(stream);

                if (stream.TryGetProperty("duration", out var durationElement) &&
                    TryReadDouble(durationElement, out var parsedDuration))
                {
                    streamDuration = parsedDuration;
                }
            }

            double? formatDuration = null;
            if (root.TryGetProperty("format", out var format) &&
                format.TryGetProperty("duration", out var formatDurationElement) &&
                TryReadDouble(formatDurationElement, out var parsedFormatDuration))
            {
                formatDuration = parsedFormatDuration;
            }

            if (width <= 0 || height <= 0)
            {
                throw new VideoProcessingException("Не удалось определить разрешение исходного видео.");
            }

            // ffmpeg автоматически поворачивает кадр по display matrix, поэтому план
            // и сохраняемые размеры должны быть в отображаемой ориентации.
            var displayWidth = width;
            var displayHeight = height;
            if (rotation is 90 or 270)
            {
                (displayWidth, displayHeight) = (height, width);
            }

            var duration = formatDuration ?? streamDuration;
            var durationSeconds = duration is > 0
                ? (int)Math.Round(duration.Value, MidpointRounding.AwayFromZero)
                : 0;

            return new VideoProbeResult(displayWidth, displayHeight, Math.Max(0, durationSeconds));
        }
        catch (JsonException ex)
        {
            throw new VideoProcessingException("Не удалось разобрать ответ ffprobe.", ex);
        }
    }

    private static int ReadRotation(JsonElement stream)
    {
        if (stream.TryGetProperty("side_data_list", out var sideDataList) &&
            sideDataList.ValueKind == JsonValueKind.Array)
        {
            foreach (var sideData in sideDataList.EnumerateArray())
            {
                if (sideData.TryGetProperty("rotation", out var rotationElement) &&
                    TryReadDouble(rotationElement, out var rotation))
                {
                    return NormalizeRotation((int)Math.Round(rotation, MidpointRounding.AwayFromZero));
                }
            }
        }

        if (stream.TryGetProperty("tags", out var tags) &&
            tags.TryGetProperty("rotate", out var rotateElement) &&
            TryReadDouble(rotateElement, out var tagRotation))
        {
            return NormalizeRotation((int)Math.Round(tagRotation, MidpointRounding.AwayFromZero));
        }

        return 0;
    }

    private static int NormalizeRotation(int rotation)
    {
        var normalized = rotation % 360;
        return normalized < 0 ? normalized + 360 : normalized;
    }

    private static bool TryReadDouble(JsonElement element, out double value)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Number:
                return element.TryGetDouble(out value);
            case JsonValueKind.String:
                return double.TryParse(
                    element.GetString(),
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out value);
            default:
                value = 0;
                return false;
        }
    }

    internal async Task<string> RunProcessAsync(
        string executable,
        IReadOnlyList<string> arguments,
        CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = executable,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        Process? process;
        try
        {
            process = Process.Start(startInfo);
        }
        catch (Win32Exception ex)
        {
            throw new VideoProcessingException(
                $"Не удалось запустить {executable}. Проверьте настройку VideoProcessing.",
                ex);
        }

        if (process == null)
        {
            throw new VideoProcessingException($"Не удалось запустить {executable}.");
        }

        using (process)
        {
            var stdoutTask = process.StandardOutput.ReadToEndAsync(CancellationToken.None);
            var stderrTask = process.StandardError.ReadToEndAsync(CancellationToken.None);

            try
            {
                await process.WaitForExitAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                await TerminateProcessAsync(process);
                await ObserveAsync(stdoutTask, stderrTask);
                throw;
            }

            var stdout = await stdoutTask;
            var stderr = await stderrTask;

            if (process.ExitCode != 0)
            {
                var details = string.IsNullOrWhiteSpace(stderr)
                    ? $"код возврата {process.ExitCode}"
                    : stderr.Trim();
                _logger.LogWarning(
                    "Процесс {Executable} завершился с ошибкой: {Details}",
                    executable,
                    details);
                throw new VideoProcessingException(
                    $"Ошибка обработки видео ({executable}): {Truncate(details, 500)}");
            }

            return stdout;
        }
    }

    private static async Task TerminateProcessAsync(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch (InvalidOperationException)
        {
            // Процесс уже завершился.
        }
        catch (Win32Exception)
        {
            // Процесс завершился или недоступен для завершения.
        }

        try
        {
            using var waitCts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await process.WaitForExitAsync(waitCts.Token);
        }
        catch (OperationCanceledException)
        {
            // Не ждём бесконечно: дерево процессов уже получило сигнал завершения.
        }
        catch (InvalidOperationException)
        {
            // Процесс уже завершился.
        }
    }

    private static async Task ObserveAsync(params Task<string>[] tasks)
    {
        foreach (var task in tasks)
        {
            try
            {
                await task.WaitAsync(TimeSpan.FromSeconds(5));
            }
            catch (Exception)
            {
                // Потоки закрываются вместе с завершённым процессом.
            }
        }
    }

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];
}
