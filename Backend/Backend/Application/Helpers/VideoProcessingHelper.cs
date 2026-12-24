using System.Data;
using System.Data.Common;
using System.Text;
using Backend.Application.Common;
using Backend.Application.Interfaces;
using Backend.Application.Notifications;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Backend.Application.Helpers;

/// <summary>
/// Очередь обработки видео и оркестрация одного задания:
/// скачивание оригинала, запуск процессора, загрузка HLS-результатов, проверка и смена статусов.
/// </summary>
public class VideoProcessingHelper
{
    public const int MaxShortDurationSeconds = 180;

    private const string TempRootName = "veyra-video-processing";

    private static readonly SemaphoreSlim InMemoryClaimLock = new(1, 1);

    private readonly ApplicationDbContext _context;
    private readonly IMediaStorage _mediaStorage;
    private readonly IVideoProcessor _processor;
    private readonly IOptions<VideoProcessingSettings> _settings;
    private readonly ILogger<VideoProcessingHelper> _logger;

    private readonly NotificationPublisher _notifications;

    public VideoProcessingHelper(
        ApplicationDbContext context,
        IMediaStorage mediaStorage,
        IVideoProcessor processor,
        IOptions<VideoProcessingSettings> settings,
        ILogger<VideoProcessingHelper> logger, NotificationPublisher notifications)
    {
        _context = context;
        _mediaStorage = mediaStorage;
        _processor = processor;
        _settings = settings;
        _logger = logger;
        _notifications = notifications;
    }

    private int MaxAttempts => Math.Max(1, _settings.Value.MaxAttempts);

    private static string TempRoot => Path.Combine(Path.GetTempPath(), TempRootName);

    /// <summary>Удаляет временные каталоги обработки, оставшиеся после аварийного завершения процесса.</summary>
    public void CleanupOrphanedTempDirectories()
    {
        try
        {
            if (Directory.Exists(TempRoot))
            {
                Directory.Delete(TempRoot, recursive: true);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "Не удалось очистить временный каталог обработки видео.");
        }
    }

    /// <summary>
    /// Возвращает в очередь только действительно зависшие задания: находящиеся в Processing,
    /// но не перехваченные дольше таймаута (<paramref name="staleBefore"/>).
    /// Задания, которые прямо сейчас обрабатывает другой экземпляр, не затрагиваются.
    /// Если попытки исчерпаны — помечает задание и видео как Failed.
    /// </summary>
    public async Task<int> RecoverStuckJobsAsync(
        DateTime staleBefore,
        CancellationToken cancellationToken = default)
    {
        var jobs = await _context.VideoProcessingJobs
            .Where(job => job.Status == VideoProcessingStatus.Processing &&
                          (job.LockedAt == null || job.LockedAt < staleBefore))
            .ToListAsync(cancellationToken);

        if (jobs.Count == 0)
        {
            return 0;
        }

        var now = DateTime.UtcNow;
        var failedVideoIds = new List<Guid>();

        foreach (var job in jobs)
        {
            job.LockedAt = null;

            if (job.Attempts >= MaxAttempts)
            {
                job.Status = VideoProcessingStatus.Failed;
                job.CompletedAt = now;
                job.ErrorMessage = "Превышено количество попыток обработки видео.";
                failedVideoIds.Add(job.VideoId);
            }
            else
            {
                job.Status = VideoProcessingStatus.Pending;
                job.StartedAt = null;
            }
        }

        if (failedVideoIds.Count > 0)
        {
            var videos = await _context.Videos
                .Where(video => failedVideoIds.Contains(video.Id) && video.Status == VideoStatus.Processing)
                .ToListAsync(cancellationToken);

            foreach (var video in videos)
            {
                video.Status = VideoStatus.Failed;
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
        return jobs.Count;
    }

    /// <summary>
    /// Атомарно забирает следующее задание из очереди. В PostgreSQL используется FOR UPDATE SKIP LOCKED,
    /// чтобы несколько экземпляров воркера не взяли одно задание.
    /// </summary>
    public async Task<VideoProcessingJob?> ClaimNextAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        if (IsNpgsql())
        {
            return await ClaimNextPostgresAsync(now, cancellationToken);
        }

        await InMemoryClaimLock.WaitAsync(cancellationToken);
        try
        {
            var job = await _context.VideoProcessingJobs
                .Where(item => item.Status == VideoProcessingStatus.Pending && item.Attempts < MaxAttempts)
                .OrderBy(item => item.CreatedAt)
                .FirstOrDefaultAsync(cancellationToken);

            if (job == null)
            {
                return null;
            }

            job.Status = VideoProcessingStatus.Processing;
            job.Attempts++;
            job.StartedAt = now;
            job.LockedAt = now;
            job.ErrorMessage = null;
            await _context.SaveChangesAsync(cancellationToken);
            return job;
        }
        finally
        {
            InMemoryClaimLock.Release();
        }
    }

    public async Task ProcessJobAsync(VideoProcessingJob job, CancellationToken cancellationToken = default)
    {
        var video = await _context.Videos.FirstOrDefaultAsync(
            item => item.Id == job.VideoId,
            cancellationToken);

        if (video == null)
        {
            await MarkJobFailedAsync(job, "Видео удалено до начала обработки.", cancellationToken);
            return;
        }

        var originalKey = video.OriginalFileKey;
        if (string.IsNullOrWhiteSpace(originalKey))
        {
            await FailAttemptAsync(job, video, "Исходный файл видео недоступен для обработки.", cancellationToken);
            return;
        }

        var workDirectory = Path.Combine(TempRoot, $"{job.Id:N}-{Guid.NewGuid():N}");
        var inputPath = Path.Combine(workDirectory, "source");
        var outputDirectory = Path.Combine(workDirectory, "output");
        var uploadedKeys = new List<string>();

        try
        {
            Directory.CreateDirectory(outputDirectory);
            await DownloadSourceAsync(originalKey, inputPath, cancellationToken);

            if (!await VideoExistsAsync(video.Id, cancellationToken))
            {
                await DeleteKeysQuietlyAsync(uploadedKeys, cancellationToken);
                await MarkJobFailedAsync(job, "Видео удалено во время обработки.", cancellationToken);
                return;
            }

            var result = await RunProcessorAsync(inputPath, outputDirectory, cancellationToken);

            if (video.ContentType == VideoContentType.Short &&
                result.Source.DurationSeconds > MaxShortDurationSeconds)
            {
                await FailInvalidDurationAsync(job, video,
                    $"Длительность Shorts не может превышать {MaxShortDurationSeconds} секунд.",
                    cancellationToken);
                return;
            }

            foreach (var relativePath in result.Files)
            {
                var normalized = NormalizeRelativePath(relativePath);
                var localPath = Path.Combine(
                    outputDirectory,
                    normalized.Replace('/', Path.DirectorySeparatorChar));

                if (!File.Exists(localPath))
                {
                    throw new VideoProcessingException($"Результат обработки не найден: {normalized}");
                }

                var key = $"videos/{video.Id}/{normalized}";
                await using var stream = new FileStream(
                    localPath,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.Read,
                    bufferSize: 81920,
                    FileOptions.Asynchronous | FileOptions.SequentialScan);
                await _mediaStorage.SaveAsync(key, stream, ResolveContentType(normalized), cancellationToken);
                uploadedKeys.Add(key);
            }

            await VerifyUploadedResultAsync(video.Id, result, cancellationToken);

            if (!await VideoExistsAsync(video.Id, cancellationToken))
            {
                await DeleteKeysQuietlyAsync(uploadedKeys, cancellationToken);
                await MarkJobFailedAsync(job, "Видео удалено во время обработки.", cancellationToken);
                return;
            }

            var now = DateTime.UtcNow;
            video.Status = VideoStatus.Ready;
            if (video.Visibility is VideoVisibility.Public or VideoVisibility.Unlisted)
            {
                video.PublishedAt ??= now;
            }
            video.Width = result.Source.Width;
            video.Height = result.Source.Height;
            video.DurationSeconds = result.Source.DurationSeconds;
            video.GeneratedThumbnailKey = VideoStorageKeys.Thumbnail(video.Id);

            await UpsertVariantsAsync(video.Id, result, now, cancellationToken);

            job.Status = VideoProcessingStatus.Completed;
            job.CompletedAt = now;
            job.ErrorMessage = null;

            await _notifications.VideoPublishedAsync(video, now, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (VideoProcessingException ex)
        {
            await DeleteKeysQuietlyAsync(uploadedKeys, cancellationToken);
            await FailAttemptAsync(job, video, ex.Message, cancellationToken);
            return;
        }
        catch (MediaStorageException ex)
        {
            _logger.LogWarning(ex, "Хранилище недоступно при обработке видео {VideoId}.", video.Id);
            await DeleteKeysQuietlyAsync(uploadedKeys, cancellationToken);
            await FailAttemptAsync(job, video, "Хранилище временно недоступно при обработке видео.", cancellationToken);
            return;
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Задание обработки видео {VideoId} было изменено параллельно.", video.Id);
            await DeleteKeysQuietlyAsync(uploadedKeys, cancellationToken);
            return;
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Не удалось сохранить результат обработки видео {VideoId}.", video.Id);
            return;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Приложение останавливается: задание остаётся Processing и будет восстановлено при старте.
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка обработки видео {VideoId}.", video.Id);
            await DeleteKeysQuietlyAsync(uploadedKeys, cancellationToken);
            await FailAttemptAsync(job, video, "Ошибка обработки видео.", cancellationToken);
            return;
        }
        finally
        {
            TryDeleteDirectory(workDirectory);
        }

        await TryDeleteOriginalAsync(video, originalKey, cancellationToken);
    }

    private async Task<VideoProcessingJob?> ClaimNextPostgresAsync(DateTime now, CancellationToken cancellationToken)
    {
        var connection = _context.Database.GetDbConnection();
        var shouldClose = connection.State != ConnectionState.Open;

        if (shouldClose)
        {
            await connection.OpenAsync(cancellationToken);
        }

        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = """
                UPDATE "VideoProcessingJobs"
                SET "Status" = @processing,
                    "Attempts" = "Attempts" + 1,
                    "StartedAt" = @now,
                    "LockedAt" = @now,
                    "ErrorMessage" = NULL
                WHERE "Id" = (
                    SELECT "Id"
                    FROM "VideoProcessingJobs"
                    WHERE "Status" = @pending AND "Attempts" < @maxAttempts
                    ORDER BY "CreatedAt"
                    LIMIT 1
                    FOR UPDATE SKIP LOCKED
                )
                RETURNING "Id";
                """;
            AddParameter(command, "processing", (int)VideoProcessingStatus.Processing);
            AddParameter(command, "pending", (int)VideoProcessingStatus.Pending);
            AddParameter(command, "maxAttempts", MaxAttempts);
            AddParameter(command, "now", now);

            var scalar = await command.ExecuteScalarAsync(cancellationToken);
            if (scalar is null or DBNull)
            {
                return null;
            }

            var jobId = (Guid)scalar;
            _context.ChangeTracker.Clear();
            return await _context.VideoProcessingJobs.FirstOrDefaultAsync(job => job.Id == jobId, cancellationToken);
        }
        finally
        {
            if (shouldClose)
            {
                await connection.CloseAsync();
            }
        }
    }

    private static void AddParameter(DbCommand command, string name, object value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }

    private bool IsNpgsql() =>
        _context.Database.ProviderName?.Contains("Npgsql", StringComparison.OrdinalIgnoreCase) == true;

    private async Task<VideoProcessingResult> RunProcessorAsync(
        string inputPath,
        string outputDirectory,
        CancellationToken cancellationToken)
    {
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromMinutes(Math.Max(1, _settings.Value.JobTimeoutMinutes)));

        try
        {
            return await _processor.ProcessAsync(inputPath, outputDirectory, timeoutCts.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new VideoProcessingException("Превышено время обработки видео.");
        }
    }

    private async Task DownloadSourceAsync(string key, string destinationPath, CancellationToken cancellationToken)
    {
        MediaFile? file;
        try
        {
            file = await _mediaStorage.OpenReadAsync(key, cancellationToken);
        }
        catch (MediaStorageException ex)
        {
            throw new VideoProcessingException("Не удалось получить исходный файл из хранилища.", ex);
        }

        if (file == null)
        {
            throw new VideoProcessingException("Исходный файл видео не найден в хранилище.");
        }

        await using (file)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);
            await using var destination = new FileStream(
                destinationPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 81920,
                FileOptions.Asynchronous | FileOptions.SequentialScan);
            await file.Content.CopyToAsync(destination, cancellationToken);
        }
    }

    private async Task UpsertVariantsAsync(
        Guid videoId,
        VideoProcessingResult result,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var existingVariants = await _context.VideoVariants
            .Where(variant => variant.VideoId == videoId && variant.Format == VideoVariantFormat.Hls)
            .ToListAsync(cancellationToken);

        foreach (var variant in result.Variants)
        {
            var playlistKey = VideoStorageKeys.VariantPlaylist(videoId, variant.Name);
            var existing = existingVariants.FirstOrDefault(item =>
                item.Width == variant.Width && item.Height == variant.Height);

            if (existing == null)
            {
                _context.VideoVariants.Add(new VideoVariant
                {
                    VideoId = videoId,
                    Format = VideoVariantFormat.Hls,
                    Width = variant.Width,
                    Height = variant.Height,
                    BitrateKbps = variant.BitrateKbps,
                    Codec = "h264",
                    FileKey = playlistKey,
                    FileSizeBytes = variant.FileSizeBytes,
                    CreatedAt = now
                });
                continue;
            }

            existing.BitrateKbps = variant.BitrateKbps;
            existing.Codec = "h264";
            existing.FileKey = playlistKey;
            existing.FileSizeBytes = variant.FileSizeBytes;
        }

        foreach (var obsolete in existingVariants.Where(item =>
                     !result.Variants.Any(variant =>
                         variant.Width == item.Width && variant.Height == item.Height)))
        {
            _context.VideoVariants.Remove(obsolete);
        }
    }

    private async Task VerifyUploadedResultAsync(
        Guid videoId,
        VideoProcessingResult result,
        CancellationToken cancellationToken)
    {
        if (result.Variants.Count == 0)
        {
            throw new VideoProcessingException("Процессор не создал ни одного HLS-варианта.");
        }

        var masterKey = VideoStorageKeys.MasterPlaylist(videoId);
        var masterText = await ReadStorageTextAsync(masterKey, cancellationToken);
        if (!masterText.Contains("#EXTM3U", StringComparison.Ordinal))
        {
            throw new VideoProcessingException("Master-плейлист повреждён.");
        }

        var masterLines = masterText
            .Replace("\r\n", "\n")
            .Split('\n')
            .Select(line => line.Trim())
            .ToList();

        foreach (var variant in result.Variants)
        {
            var expectedUri = $"{variant.Name}/playlist.m3u8";
            if (!masterLines.Contains(expectedUri, StringComparer.Ordinal))
            {
                throw new VideoProcessingException($"Master-плейлист не содержит вариант {variant.Name}.");
            }

            var playlistKey = VideoStorageKeys.VariantPlaylist(videoId, variant.Name);
            var playlistText = await ReadStorageTextAsync(playlistKey, cancellationToken);
            var segments = playlistText
                .Replace("\r\n", "\n")
                .Split('\n')
                .Select(line => line.Trim())
                .Where(line => line.Length > 0 && !line.StartsWith('#'))
                .ToList();

            if (segments.Count == 0)
            {
                throw new VideoProcessingException($"Плейлист варианта {variant.Name} не содержит сегментов.");
            }

            foreach (var segment in segments)
            {
                if (!IsSafeSegmentName(segment))
                {
                    throw new VideoProcessingException($"Плейлист варианта {variant.Name} содержит некорректную ссылку на сегмент.");
                }

                var segmentKey = $"{VideoStorageKeys.VariantDirectory(videoId, variant.Name)}/{segment}";
                if (!await _mediaStorage.ExistsAsync(segmentKey, cancellationToken))
                {
                    throw new VideoProcessingException($"Сегмент {segment} варианта {variant.Name} не найден в хранилище.");
                }
            }
        }

        var thumbnailKey = VideoStorageKeys.Thumbnail(videoId);
        if (!await _mediaStorage.ExistsAsync(thumbnailKey, cancellationToken))
        {
            throw new VideoProcessingException("Обложка первого кадра не найдена в хранилище.");
        }

        foreach (var relativePath in result.Files)
        {
            var key = $"videos/{videoId}/{NormalizeRelativePath(relativePath)}";
            if (!await _mediaStorage.ExistsAsync(key, cancellationToken))
            {
                throw new VideoProcessingException($"Результат обработки отсутствует в хранилище: {relativePath}");
            }
        }
    }

    private async Task<string> ReadStorageTextAsync(string key, CancellationToken cancellationToken)
    {
        MediaFile? file;
        try
        {
            file = await _mediaStorage.OpenReadAsync(key, cancellationToken);
        }
        catch (MediaStorageException ex)
        {
            throw new VideoProcessingException("Не удалось прочитать результат обработки из хранилища.", ex);
        }

        if (file == null)
        {
            throw new VideoProcessingException("Результат обработки не найден в хранилище.");
        }

        await using (file)
        {
            using var reader = new StreamReader(file.Content, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: false);
            return await reader.ReadToEndAsync(cancellationToken);
        }
    }

    private async Task TryDeleteOriginalAsync(
        Video video,
        string originalKey,
        CancellationToken cancellationToken)
    {
        try
        {
            await _mediaStorage.DeleteAsync(originalKey, cancellationToken);
        }
        catch (MediaStorageException ex)
        {
            _logger.LogWarning(ex, "Не удалось удалить оригинал видео {VideoId} после обработки.", video.Id);
            return;
        }

        video.OriginalFileKey = null;
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            _logger.LogWarning(ex, "Не удалось очистить ключ оригинала видео {VideoId}.", video.Id);
        }
    }

    private async Task FailInvalidDurationAsync(
        VideoProcessingJob job,
        Video video,
        string message,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        job.Status = VideoProcessingStatus.Failed;
        job.CompletedAt = now;
        job.ErrorMessage = Truncate(message, 2000);
        if (video.Status == VideoStatus.Processing)
        {
            video.Status = VideoStatus.Failed;
        }

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Задание обработки видео {VideoId} было изменено параллельно.", video.Id);
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Не удалось сохранить ошибку проверки длительности видео {VideoId}.", video.Id);
        }
    }

    private async Task FailAttemptAsync(
        VideoProcessingJob job,
        Video video,
        string message,
        CancellationToken cancellationToken)
    {
        job.ErrorMessage = Truncate(message, 2000);

        if (job.Attempts >= MaxAttempts)
        {
            job.Status = VideoProcessingStatus.Failed;
            job.CompletedAt = DateTime.UtcNow;
            if (video.Status == VideoStatus.Processing)
            {
                video.Status = VideoStatus.Failed;
            }
        }
        else
        {
            job.Status = VideoProcessingStatus.Pending;
            job.StartedAt = null;
            job.LockedAt = null;
        }

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Задание обработки видео {VideoId} было изменено параллельно.", video.Id);
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Не удалось сохранить ошибку обработки видео {VideoId}.", video.Id);
        }
    }

    private async Task MarkJobFailedAsync(
        VideoProcessingJob job,
        string message,
        CancellationToken cancellationToken)
    {
        job.Status = VideoProcessingStatus.Failed;
        job.ErrorMessage = Truncate(message, 2000);
        job.CompletedAt = DateTime.UtcNow;

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            _logger.LogWarning(ex, "Не удалось обновить задание обработки видео {VideoId}.", job.VideoId);
        }
    }

    private async Task<bool> VideoExistsAsync(Guid videoId, CancellationToken cancellationToken) =>
        await _context.Videos.AsNoTracking().AnyAsync(video => video.Id == videoId, cancellationToken);

    private async Task DeleteKeysQuietlyAsync(IEnumerable<string> keys, CancellationToken cancellationToken)
    {
        foreach (var key in keys)
        {
            try
            {
                await _mediaStorage.DeleteAsync(key, cancellationToken);
            }
            catch (MediaStorageException ex)
            {
                _logger.LogWarning(ex, "Не удалось удалить промежуточный файл обработки {Key}.", key);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    private static string NormalizeRelativePath(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            throw new VideoProcessingException("Пустой путь результата обработки.");
        }

        var segments = relativePath.Replace('\\', '/').Split('/');
        foreach (var segment in segments)
        {
            if (segment.Length == 0 ||
                segment is "." or ".." ||
                segment.Contains(':') ||
                segment.Any(char.IsControl))
            {
                throw new VideoProcessingException("Некорректный путь результата обработки.");
            }
        }

        return string.Join('/', segments);
    }

    private static bool IsSafeSegmentName(string value)
    {
        if (value.Length is 0 or > 128 ||
            !value.EndsWith(".ts", StringComparison.Ordinal) ||
            value.Contains("..", StringComparison.Ordinal))
        {
            return false;
        }

        return value.All(ch => char.IsAsciiLetterOrDigit(ch) || ch is '_' or '-' or '.');
    }

    private static string ResolveContentType(string relativePath) =>
        Path.GetExtension(relativePath).ToLowerInvariant() switch
        {
            ".m3u8" => "application/vnd.apple.mpegurl",
            ".ts" => "video/mp2t",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            _ => "application/octet-stream"
        };

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];

    private static void TryDeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Временные файлы не должны скрывать исходную ошибку обработки.
        }
    }
}
