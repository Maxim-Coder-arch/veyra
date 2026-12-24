using Backend.Application.Common;
using Backend.Application.Contracts.Videos;
using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Helpers;

/// <summary>
/// Сценарии прямой multipart-загрузки исходного файла видео: браузер загружает части
/// напрямую в хранилище по временным ссылкам, backend контент видео не принимает.
/// Источник истины по загруженным частям — хранилище, в PostgreSQL хранится сессия.
/// Переходы состояний сессии выполняются условным UPDATE по статусу (токен конкурентности),
/// поэтому параллельные Complete/Cancel/Expire не перезаписывают друг друга.
/// </summary>
public class VideoUploadHelper
{
    // Максимальный размер исходного файла — 10 GiB.
    public const long MaxFileSizeBytes = 10L * 1024 * 1024 * 1024;
    public const long MaxFileSizeGb = MaxFileSizeBytes / (1024 * 1024 * 1024);

    // Размер части — 32 MiB (больше минимальных 5 MiB, которые требует S3).
    public const long PartSizeBytes = 32L * 1024 * 1024;

    // S3 допускает не более 10 000 частей.
    public const int MaxParts = 10000;

    public static readonly TimeSpan SessionLifetime = TimeSpan.FromHours(24);
    public static readonly TimeSpan PartUrlLifetime = TimeSpan.FromMinutes(15);

    public const int MaxFileNameLength = 255;

    // Допустимые MIME-типы исходного видео. MIME и расширение не подтверждают
    // реальный формат файла: проверка формата появится вместе с FFmpeg.
    private static readonly Dictionary<string, string> AllowedVideoContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["video/mp4"] = ".mp4",
        ["video/webm"] = ".webm",
        ["video/quicktime"] = ".mov",
        ["video/x-matroska"] = ".mkv",
        ["video/x-msvideo"] = ".avi",
        ["video/mpeg"] = ".mpeg",
        ["video/3gpp"] = ".3gp",
        ["video/ogg"] = ".ogv",
        ["video/x-m4v"] = ".m4v"
    };

    private readonly ApplicationDbContext _context;
    private readonly IMediaStorage _mediaStorage;

    public VideoUploadHelper(ApplicationDbContext context, IMediaStorage mediaStorage)
    {
        _context = context;
        _mediaStorage = mediaStorage;
    }

    public async Task<OperationResult<VideoUploadSessionResponse>> CreateAsync(
        CreateVideoUploadRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var fileName = NormalizeFileName(request.FileName);
        if (fileName == null)
        {
            return OperationResult<VideoUploadSessionResponse>.BadRequest(
                $"Некорректное имя файла. Оно не должно быть пустым, содержать управляющие символы и разделители пути, а также быть длиннее {MaxFileNameLength} символов");
        }

        var (resolvedContentType, videoContentType, typeError) = ResolveRequestTypes(request);
        if (typeError != null)
        {
            return OperationResult<VideoUploadSessionResponse>.BadRequest(typeError);
        }

        var contentType = resolvedContentType!;

        if (request.FileSize <= 0 || request.FileSize > MaxFileSizeBytes)
        {
            return OperationResult<VideoUploadSessionResponse>.BadRequest(
                $"Размер файла должен быть больше 0 и не превышать {MaxFileSizeBytes} байт ({MaxFileSizeGb} ГБ)");
        }

        var totalParts = (int)((request.FileSize + PartSizeBytes - 1) / PartSizeBytes);
        if (totalParts < 1 || totalParts > MaxParts)
        {
            return OperationResult<VideoUploadSessionResponse>.BadRequest(
                $"Количество частей файла должно быть от 1 до {MaxParts}");
        }

        var title = string.IsNullOrWhiteSpace(request.Title)
            ? Truncate(fileName, VideoHelper.MaxTitleLength)
            : request.Title.Trim();

        if (title.Length == 0)
        {
            return OperationResult<VideoUploadSessionResponse>.BadRequest("Название видео обязательно");
        }

        if (title.Length > VideoHelper.MaxTitleLength)
        {
            return OperationResult<VideoUploadSessionResponse>.BadRequest(
                $"Название видео должно содержать не более {VideoHelper.MaxTitleLength} символов");
        }

        if (!Enum.IsDefined(request.Visibility))
        {
            return OperationResult<VideoUploadSessionResponse>.BadRequest("Недопустимая видимость видео");
        }

        if (request.CategoryId == Guid.Empty)
        {
            return OperationResult<VideoUploadSessionResponse>.BadRequest("Категория обязательна");
        }

        var categoryExists = await _context.Categories
            .AsNoTracking()
            .AnyAsync(c => c.Id == request.CategoryId, cancellationToken);
        if (!categoryExists)
        {
            return OperationResult<VideoUploadSessionResponse>.BadRequest("Категория не найдена");
        }

        var channelId = await _context.Channels
            .AsNoTracking()
            .Where(c => c.UserId == userId)
            .Select(c => (Guid?)c.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (channelId == null)
        {
            return OperationResult<VideoUploadSessionResponse>.NotFound("Канал автора не найден");
        }

        var videoId = Guid.NewGuid();
        var storageKey = BuildStorageKey(videoId);

        string uploadId;
        try
        {
            uploadId = await _mediaStorage.InitiateMultipartUploadAsync(storageKey, contentType, cancellationToken);
        }
        catch (MediaStorageException)
        {
            return OperationResult<VideoUploadSessionResponse>.ServiceUnavailable(
                "Хранилище временно недоступно. Повторите попытку позже");
        }

        var now = DateTime.UtcNow;

        // Черновик видео: не виден другим пользователям и не готов к воспроизведению.
        // Статус сессии загрузки хранится отдельно и не смешивается со статусом обработки видео.
        var video = new Video
        {
            Id = videoId,
            Title = title,
            Description = string.Empty,
            VideoUrl = string.Empty,
            CategoryId = request.CategoryId,
            AuthorId = userId,
            ChannelId = channelId.Value,
            ContentType = videoContentType,
            Status = VideoStatus.Uploading,
            Visibility = request.Visibility,
            OriginalFileKey = storageKey,
            FileSizeBytes = request.FileSize,
            ViewsCount = 0,
            CreatedAt = now
        };

        var session = new VideoUploadSession
        {
            Id = Guid.NewGuid(),
            VideoId = videoId,
            UserId = userId,
            StorageUploadId = uploadId,
            StorageKey = storageKey,
            FileName = fileName,
            ContentType = contentType,
            FileSize = request.FileSize,
            PartSize = PartSizeBytes,
            TotalParts = totalParts,
            Status = VideoUploadStatus.Initiated,
            CreatedAt = now,
            ExpiresAt = now.Add(SessionLifetime)
        };

        _context.Videos.Add(video);
        _context.VideoUploadSessions.Add(session);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // Если сессию не удалось сохранить, незавершённая multipart-загрузка в хранилище не нужна.
            await TryAbortAsync(storageKey, uploadId, cancellationToken);
            throw;
        }

        return OperationResult<VideoUploadSessionResponse>.Created(
            ToResponse(session, Array.Empty<MediaUploadedPart>()));
    }

    /// <summary>Активные (не завершённые, не отменённые, не истёкшие) сессии загрузки пользователя.</summary>
    public async Task<OperationResult<List<VideoUploadSummaryResponse>>> GetMyAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var sessions = await _context.VideoUploadSessions
            .AsNoTracking()
            .Where(session => session.UserId == userId &&
                              (session.Status == VideoUploadStatus.Initiated ||
                               session.Status == VideoUploadStatus.Uploading ||
                               session.Status == VideoUploadStatus.Completing) &&
                              session.ExpiresAt > now)
            .OrderByDescending(session => session.CreatedAt)
            .ToListAsync(cancellationToken);

        return OperationResult<List<VideoUploadSummaryResponse>>.Success(
            sessions.Select(ToSummary).ToList());
    }

    public async Task<OperationResult<VideoUploadSessionResponse>> GetStateAsync(
        Guid sessionId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var session = await FindOwnedSessionAsync(sessionId, userId, cancellationToken);
        if (session == null)
        {
            return OperationResult<VideoUploadSessionResponse>.NotFound();
        }

        if (IsExpired(session, DateTime.UtcNow) && CanExpire(session.Status))
        {
            await ExpireAsync(session, cancellationToken);
            return OperationResult<VideoUploadSessionResponse>.Success(
                ToResponse(session, Array.Empty<MediaUploadedPart>()));
        }

        IReadOnlyList<MediaUploadedPart> uploadedParts = Array.Empty<MediaUploadedPart>();
        if (session.Status is VideoUploadStatus.Initiated or VideoUploadStatus.Uploading)
        {
            try
            {
                uploadedParts = await _mediaStorage.ListUploadedPartsAsync(
                    session.StorageKey,
                    session.StorageUploadId,
                    cancellationToken);
            }
            catch (MediaStorageException)
            {
                return OperationResult<VideoUploadSessionResponse>.ServiceUnavailable(
                    "Хранилище временно недоступно. Повторите попытку позже");
            }

            if (session.Status == VideoUploadStatus.Initiated && uploadedParts.Count > 0)
            {
                session.Status = VideoUploadStatus.Uploading;
                try
                {
                    await _context.SaveChangesAsync(cancellationToken);
                }
                catch (DbUpdateConcurrencyException)
                {
                    // Статус изменился параллельно (например, сессию отменили или завершают):
                    // показываем актуальное состояние, части из хранилища уже не актуальны.
                    await _context.Entry(session).ReloadAsync(cancellationToken);
                    uploadedParts = Array.Empty<MediaUploadedPart>();
                }
            }
        }

        return OperationResult<VideoUploadSessionResponse>.Success(ToResponse(session, uploadedParts));
    }

    public async Task<OperationResult<List<VideoUploadPartUrlResponse>>> RequestPartUrlsAsync(
        Guid sessionId,
        Guid userId,
        RequestVideoUploadPartUrlsRequest request,
        CancellationToken cancellationToken = default)
    {
        var session = await FindOwnedSessionAsync(sessionId, userId, cancellationToken);
        if (session == null)
        {
            return OperationResult<List<VideoUploadPartUrlResponse>>.NotFound();
        }

        if (IsExpired(session, DateTime.UtcNow) && CanExpire(session.Status))
        {
            await ExpireAsync(session, cancellationToken);
            return OperationResult<List<VideoUploadPartUrlResponse>>.Conflict(
                DescribeExpiredOrInactive(session.Status));
        }

        if (session.Status is not (VideoUploadStatus.Initiated or VideoUploadStatus.Uploading))
        {
            return OperationResult<List<VideoUploadPartUrlResponse>>.Conflict(DescribeInactiveStatus(session.Status));
        }

        var partNumbers = request.PartNumbers;
        if (partNumbers == null || partNumbers.Count == 0)
        {
            return OperationResult<List<VideoUploadPartUrlResponse>>.BadRequest("Укажите номера частей для загрузки");
        }

        if (partNumbers.Count > session.TotalParts)
        {
            return OperationResult<List<VideoUploadPartUrlResponse>>.BadRequest(
                $"Количество запрошенных частей не может превышать {session.TotalParts}");
        }

        var seen = new HashSet<int>();
        foreach (var partNumber in partNumbers)
        {
            if (partNumber < 1 || partNumber > session.TotalParts)
            {
                return OperationResult<List<VideoUploadPartUrlResponse>>.BadRequest(
                    $"Номер части должен быть в диапазоне от 1 до {session.TotalParts}");
            }

            if (!seen.Add(partNumber))
            {
                return OperationResult<List<VideoUploadPartUrlResponse>>.BadRequest(
                    "Номера частей не должны повторяться");
            }
        }

        var urls = new List<VideoUploadPartUrlResponse>(partNumbers.Count);
        foreach (var partNumber in partNumbers)
        {
            MediaUploadPartUrl? partUrl;
            try
            {
                partUrl = await _mediaStorage.GetUploadPartUrlAsync(
                    session.StorageKey,
                    session.StorageUploadId,
                    partNumber,
                    PartUrlLifetime,
                    cancellationToken);
            }
            catch (MediaStorageException)
            {
                return OperationResult<List<VideoUploadPartUrlResponse>>.ServiceUnavailable(
                    "Хранилище временно недоступно. Повторите попытку позже");
            }

            if (partUrl == null)
            {
                return OperationResult<List<VideoUploadPartUrlResponse>>.ServiceUnavailable(
                    "Хранилище не поддерживает прямую загрузку частей по ссылке");
            }

            urls.Add(new VideoUploadPartUrlResponse
            {
                PartNumber = partNumber,
                Url = partUrl.Url.ToString(),
                ExpiresAt = partUrl.ExpiresAt.UtcDateTime
            });
        }

        if (session.Status == VideoUploadStatus.Initiated)
        {
            session.Status = VideoUploadStatus.Uploading;
            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                await _context.Entry(session).ReloadAsync(cancellationToken);
                if (session.Status is not (VideoUploadStatus.Initiated or VideoUploadStatus.Uploading))
                {
                    return OperationResult<List<VideoUploadPartUrlResponse>>.Conflict(
                        DescribeInactiveStatus(session.Status));
                }
            }
        }

        return OperationResult<List<VideoUploadPartUrlResponse>>.Success(urls);
    }

    public async Task<OperationResult<VideoUploadSessionResponse>> CompleteAsync(
        Guid sessionId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var session = await FindOwnedSessionAsync(sessionId, userId, cancellationToken);
        if (session == null)
        {
            return OperationResult<VideoUploadSessionResponse>.NotFound();
        }

        var now = DateTime.UtcNow;

        if (session.Status == VideoUploadStatus.Completed)
        {
            return OperationResult<VideoUploadSessionResponse>.Conflict("Загрузка уже завершена");
        }

        if (session.Status is VideoUploadStatus.Cancelled or VideoUploadStatus.Expired or VideoUploadStatus.Failed)
        {
            return OperationResult<VideoUploadSessionResponse>.Conflict(DescribeInactiveStatus(session.Status));
        }

        if (session.Status == VideoUploadStatus.Completing)
        {
            // Предыдущая попытка могла завершить загрузку в хранилище, но не сохранить результат в БД.
            return await RecoverCompletingAsync(session, now, cancellationToken);
        }

        if (IsExpired(session, now))
        {
            await ExpireAsync(session, cancellationToken);
            return OperationResult<VideoUploadSessionResponse>.Conflict(
                DescribeExpiredOrInactive(session.Status));
        }

        // Клиенту не доверяем: список частей и их размеры берём из хранилища.
        IReadOnlyList<MediaUploadedPart> uploadedParts;
        try
        {
            uploadedParts = await _mediaStorage.ListUploadedPartsAsync(
                session.StorageKey,
                session.StorageUploadId,
                cancellationToken);
        }
        catch (MediaStorageException ex) when (ex.IsUploadNotFound)
        {
            return await MarkFailedAsync(session, cancellationToken);
        }
        catch (MediaStorageException)
        {
            return OperationResult<VideoUploadSessionResponse>.ServiceUnavailable(
                "Хранилище временно недоступно. Повторите попытку позже");
        }

        var validationError = ValidateUploadedParts(session, uploadedParts);
        if (validationError != null)
        {
            if (session.Status == VideoUploadStatus.Initiated && uploadedParts.Count > 0)
            {
                session.Status = VideoUploadStatus.Uploading;
                try
                {
                    await _context.SaveChangesAsync(cancellationToken);
                }
                catch (DbUpdateConcurrencyException)
                {
                    await _context.Entry(session).ReloadAsync(cancellationToken);
                }
            }

            return OperationResult<VideoUploadSessionResponse>.BadRequest(validationError);
        }

        var orderedParts = uploadedParts.OrderBy(part => part.PartNumber).ToList();

        // Атомарный переход в Completing: с этого момента отмена сессии невозможна,
        // а параллельная попытка завершения увидит Completing и не запустит S3 Complete повторно.
        session.Status = VideoUploadStatus.Completing;
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await _context.Entry(session).ReloadAsync(cancellationToken);
            return await ResolveTransitionConflictAsync(session, now, cancellationToken);
        }

        try
        {
            await _mediaStorage.CompleteMultipartUploadAsync(
                session.StorageKey,
                session.StorageUploadId,
                orderedParts,
                cancellationToken);
        }
        catch (MediaStorageException ex) when (ex.IsUploadNotFound)
        {
            return await RecoverAfterStorageCompleteAsync(session, now, cancellationToken);
        }
        catch (MediaStorageException)
        {
            // Хранилище не завершило загрузку: возвращаем сессию в активное состояние,
            // чтобы клиент мог повторить завершение.
            return await RevertCompletingAsync(session, cancellationToken);
        }

        return await SaveCompletedAsync(session, orderedParts, now, cancellationToken);
    }

    public async Task<OperationResult> CancelAsync(
        Guid sessionId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var session = await FindOwnedSessionAsync(sessionId, userId, cancellationToken);
        if (session == null)
        {
            return OperationResult.NotFound();
        }

        switch (session.Status)
        {
            case VideoUploadStatus.Cancelled:
                // Повторная отмена идемпотентна и доводит прерывание загрузки в хранилище.
                return await CompleteCancelledAsync(session, cancellationToken);
            case VideoUploadStatus.Completed:
                return OperationResult.Conflict("Загрузка уже завершена");
            case VideoUploadStatus.Completing:
                return OperationResult.Conflict("Загрузка уже завершается и не может быть отменена");
            case VideoUploadStatus.Expired:
                return OperationResult.Conflict(DescribeInactiveStatus(VideoUploadStatus.Expired));
            case VideoUploadStatus.Failed:
                return OperationResult.Conflict(DescribeInactiveStatus(VideoUploadStatus.Failed));
        }

        // Атомарный переход в Cancelled: после него Complete не сможет начать завершение в хранилище.
        session.Status = VideoUploadStatus.Cancelled;
        session.CompletedAt = null;
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await _context.Entry(session).ReloadAsync(cancellationToken);
            return await ResolveCancelConflictAsync(session, cancellationToken);
        }

        return await CompleteCancelledAsync(session, cancellationToken);
    }

    private async Task<OperationResult> ResolveCancelConflictAsync(
        VideoUploadSession session,
        CancellationToken cancellationToken)
    {
        return session.Status switch
        {
            VideoUploadStatus.Cancelled => await CompleteCancelledAsync(session, cancellationToken),
            VideoUploadStatus.Completed => OperationResult.Conflict("Загрузка уже завершена"),
            VideoUploadStatus.Completing => OperationResult.Conflict("Загрузка уже завершается и не может быть отменена"),
            VideoUploadStatus.Expired => OperationResult.Conflict(DescribeInactiveStatus(VideoUploadStatus.Expired)),
            VideoUploadStatus.Failed => OperationResult.Conflict(DescribeInactiveStatus(VideoUploadStatus.Failed)),
            _ => OperationResult.ServiceUnavailable("Состояние загрузки изменилось. Повторите запрос")
        };
    }

    private async Task<OperationResult> CompleteCancelledAsync(
        VideoUploadSession session,
        CancellationToken cancellationToken)
    {
        await MarkVideoFailedAsync(session.VideoId, cancellationToken);
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            return OperationResult.ServiceUnavailable(
                "Не удалось сохранить состояние загрузки. Повторите запрос отмены");
        }

        try
        {
            await _mediaStorage.AbortMultipartUploadAsync(
                session.StorageKey,
                session.StorageUploadId,
                cancellationToken);
        }
        catch (MediaStorageException)
        {
            return OperationResult.ServiceUnavailable(
                "Хранилище временно недоступно. Повторите попытку позже");
        }

        return OperationResult.Success();
    }

    private async Task<OperationResult<VideoUploadSessionResponse>> ResolveTransitionConflictAsync(
        VideoUploadSession session,
        DateTime now,
        CancellationToken cancellationToken)
    {
        return session.Status switch
        {
            VideoUploadStatus.Completed => OperationResult<VideoUploadSessionResponse>.Conflict("Загрузка уже завершена"),
            VideoUploadStatus.Completing => await RecoverCompletingAsync(session, now, cancellationToken),
            VideoUploadStatus.Cancelled => OperationResult<VideoUploadSessionResponse>.Conflict(
                DescribeInactiveStatus(VideoUploadStatus.Cancelled)),
            VideoUploadStatus.Expired => OperationResult<VideoUploadSessionResponse>.Conflict(
                DescribeInactiveStatus(VideoUploadStatus.Expired)),
            VideoUploadStatus.Failed => OperationResult<VideoUploadSessionResponse>.Conflict(
                DescribeInactiveStatus(VideoUploadStatus.Failed)),
            _ => OperationResult<VideoUploadSessionResponse>.ServiceUnavailable(
                "Состояние загрузки изменилось. Повторите запрос")
        };
    }

    private async Task<OperationResult<VideoUploadSessionResponse>> RecoverCompletingAsync(
        VideoUploadSession session,
        DateTime now,
        CancellationToken cancellationToken)
    {
        // Завершение уже выполняется другой попыткой: не трогаем статус и не запускаем S3 Complete повторно.
        // Если объект уже появился в хранилище, значит прошлая попытка завершила S3, но не сохранила результат.
        bool exists;
        try
        {
            exists = await _mediaStorage.ExistsAsync(session.StorageKey, cancellationToken);
        }
        catch (MediaStorageException)
        {
            return OperationResult<VideoUploadSessionResponse>.ServiceUnavailable(
                "Хранилище временно недоступно. Повторите попытку позже");
        }

        if (!exists)
        {
            return OperationResult<VideoUploadSessionResponse>.Conflict(
                "Загрузка уже завершается. Повторите запрос завершения позже");
        }

        return await SaveCompletedAsync(session, Array.Empty<MediaUploadedPart>(), now, cancellationToken);
    }

    private async Task<OperationResult<VideoUploadSessionResponse>> RevertCompletingAsync(
        VideoUploadSession session,
        CancellationToken cancellationToken)
    {
        session.Status = VideoUploadStatus.Uploading;
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await _context.Entry(session).ReloadAsync(cancellationToken);
            return OperationResult<VideoUploadSessionResponse>.Conflict(DescribeInactiveStatus(session.Status));
        }

        return OperationResult<VideoUploadSessionResponse>.ServiceUnavailable(
            "Хранилище временно недоступно. Повторите попытку позже");
    }

    private async Task<OperationResult<VideoUploadSessionResponse>> RecoverAfterStorageCompleteAsync(
        VideoUploadSession session,
        DateTime now,
        CancellationToken cancellationToken)
    {
        // Объект в хранилище появляется только после успешного завершения multipart-загрузки.
        bool exists;
        try
        {
            exists = await _mediaStorage.ExistsAsync(session.StorageKey, cancellationToken);
        }
        catch (MediaStorageException)
        {
            return OperationResult<VideoUploadSessionResponse>.ServiceUnavailable(
                "Хранилище временно недоступно. Повторите попытку позже");
        }

        if (!exists)
        {
            return await MarkFailedAsync(session, cancellationToken);
        }

        return await SaveCompletedAsync(session, Array.Empty<MediaUploadedPart>(), now, cancellationToken);
    }

    private async Task<OperationResult<VideoUploadSessionResponse>> SaveCompletedAsync(
        VideoUploadSession session,
        IReadOnlyList<MediaUploadedPart> uploadedParts,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var video = await _context.Videos.FirstOrDefaultAsync(v => v.Id == session.VideoId, cancellationToken);

        // Переход сессии Completing -> Completed, обновление видео и постановка задания обработки
        // сохраняются одним SaveChangesAsync: EF Core выполняет все изменения в одной транзакции,
        // поэтому при ошибке откатывается весь набор изменений.
        session.Status = VideoUploadStatus.Completed;
        session.CompletedAt = now;

        if (video != null)
        {
            video.OriginalFileKey = session.StorageKey;
            video.FileSizeBytes = session.FileSize;

            if (video.Status == VideoStatus.Uploading)
            {
                // После успешной загрузки видео уходит в обработку и становится доступным
                // только после перехода в Ready.
                video.Status = VideoStatus.Processing;

                var job = await _context.VideoProcessingJobs
                    .FirstOrDefaultAsync(item => item.VideoId == video.Id, cancellationToken);
                if (job == null)
                {
                    _context.VideoProcessingJobs.Add(new VideoProcessingJob
                    {
                        VideoId = video.Id,
                        Status = VideoProcessingStatus.Pending,
                        CreatedAt = now
                    });
                }
                else if (job.Status is VideoProcessingStatus.Completed or VideoProcessingStatus.Failed)
                {
                    job.Status = VideoProcessingStatus.Pending;
                    job.Attempts = 0;
                    job.StartedAt = null;
                    job.LockedAt = null;
                    job.CompletedAt = null;
                    job.ErrorMessage = null;
                }
            }
        }

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await _context.Entry(session).ReloadAsync(cancellationToken);
            return await ResolveTransitionConflictAsync(session, now, cancellationToken);
        }
        catch (DbUpdateException)
        {
            // В БД остаётся статус Completing: повторный запрос завершения
            // увидит готовый объект в хранилище и зафиксирует результат.
            return OperationResult<VideoUploadSessionResponse>.ServiceUnavailable(
                "Не удалось сохранить результат загрузки. Повторите запрос завершения");
        }

        return OperationResult<VideoUploadSessionResponse>.Success(ToResponse(session, uploadedParts));
    }

    private async Task<OperationResult<VideoUploadSessionResponse>> MarkFailedAsync(
        VideoUploadSession session,
        CancellationToken cancellationToken)
    {
        session.Status = VideoUploadStatus.Failed;
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await _context.Entry(session).ReloadAsync(cancellationToken);
            return await ResolveTransitionConflictAsync(session, DateTime.UtcNow, cancellationToken);
        }

        await MarkVideoFailedAsync(session.VideoId, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return OperationResult<VideoUploadSessionResponse>.Conflict(
            "Загрузка не найдена в хранилище. Создайте новую сессию загрузки");
    }

    private async Task ExpireAsync(VideoUploadSession session, CancellationToken cancellationToken)
    {
        // Атомарный переход в Expired: не истекаем сессию, которую уже завершают или завершили.
        session.Status = VideoUploadStatus.Expired;
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await _context.Entry(session).ReloadAsync(cancellationToken);
            return;
        }

        await MarkVideoFailedAsync(session.VideoId, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        await TryAbortAsync(session.StorageKey, session.StorageUploadId, cancellationToken);
    }

    private async Task MarkVideoFailedAsync(Guid videoId, CancellationToken cancellationToken)
    {
        var video = await _context.Videos.FirstOrDefaultAsync(v => v.Id == videoId, cancellationToken);
        if (video != null)
        {
            video.Status = VideoStatus.Failed;
        }
    }

    private async Task TryAbortAsync(string storageKey, string uploadId, CancellationToken cancellationToken)
    {
        try
        {
            await _mediaStorage.AbortMultipartUploadAsync(storageKey, uploadId, cancellationToken);
        }
        catch (MediaStorageException)
        {
            // Очистка хранилища при истечении/сбое не должна скрывать исходную причину.
        }
    }

    private Task<VideoUploadSession?> FindOwnedSessionAsync(
        Guid sessionId,
        Guid userId,
        CancellationToken cancellationToken) =>
        _context.VideoUploadSessions.FirstOrDefaultAsync(
            session => session.Id == sessionId && session.UserId == userId,
            cancellationToken);

    private static bool CanExpire(VideoUploadStatus status) =>
        status is VideoUploadStatus.Initiated or VideoUploadStatus.Uploading;

    private static bool IsExpired(VideoUploadSession session, DateTime now) =>
        session.ExpiresAt <= now;

    private static string DescribeExpiredOrInactive(VideoUploadStatus status) =>
        CanExpire(status)
            ? "Сессия загрузки истекла. Создайте новую сессию загрузки"
            : DescribeInactiveStatus(status);

    private static string DescribeInactiveStatus(VideoUploadStatus status) => status switch
    {
        VideoUploadStatus.Completing => "Загрузка уже завершается",
        VideoUploadStatus.Completed => "Загрузка уже завершена",
        VideoUploadStatus.Cancelled => "Загрузка отменена",
        VideoUploadStatus.Expired => "Сессия загрузки истекла. Создайте новую сессию загрузки",
        VideoUploadStatus.Failed => "Загрузка завершилась ошибкой. Создайте новую сессию загрузки",
        _ => "Загрузка недоступна"
    };

    private static string? ValidateUploadedParts(
        VideoUploadSession session,
        IReadOnlyList<MediaUploadedPart> uploadedParts)
    {
        var byNumber = new Dictionary<int, MediaUploadedPart>();
        foreach (var part in uploadedParts)
        {
            if (part.PartNumber < 1 || part.PartNumber > session.TotalParts)
            {
                return "Хранилище вернуло часть с некорректным номером";
            }

            if (!byNumber.TryAdd(part.PartNumber, part))
            {
                return "Хранилище вернуло повторяющийся номер части";
            }
        }

        var missing = new List<int>();
        for (var partNumber = 1; partNumber <= session.TotalParts; partNumber++)
        {
            if (!byNumber.ContainsKey(partNumber))
            {
                missing.Add(partNumber);
            }
        }

        if (missing.Count > 0)
        {
            var preview = string.Join(", ", missing.Take(10));
            if (missing.Count > 10)
            {
                preview += " и другие";
            }

            return $"Загружены не все части. Отсутствуют части: {preview}";
        }

        long totalSize = 0;
        for (var partNumber = 1; partNumber <= session.TotalParts; partNumber++)
        {
            var part = byNumber[partNumber];
            var expectedSize = partNumber < session.TotalParts
                ? session.PartSize
                : session.FileSize - session.PartSize * (session.TotalParts - 1);

            if (part.Size != expectedSize)
            {
                return $"Размер части {partNumber} не совпадает с ожидаемым: {part.Size} вместо {expectedSize} байт";
            }

            totalSize += part.Size;
        }

        if (totalSize != session.FileSize)
        {
            return "Итоговый размер загруженного файла не совпадает с заявленным";
        }

        return null;
    }

    private static string? NormalizeFileName(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return null;
        }

        var trimmed = fileName.Trim();
        if (trimmed.Length > MaxFileNameLength || trimmed is "." or "..")
        {
            return null;
        }

        foreach (var ch in trimmed)
        {
            if (char.IsControl(ch) || ch is '/' or '\\')
            {
                return null;
            }
        }

        return trimmed;
    }

    private static (string? MimeType, VideoContentType ContentType, string? Error) ResolveRequestTypes(
        CreateVideoUploadRequest request)
    {
        var rawMimeType = request.MimeType;
        var rawContentType = request.ContentType?.Trim();
        var videoContentType = VideoContentType.Video;

        if (!string.IsNullOrEmpty(rawContentType))
        {
            if (rawContentType.Contains('/'))
            {
                // Обратная совместимость: ранее поле ContentType содержало MIME-тип файла.
                if (string.IsNullOrWhiteSpace(rawMimeType))
                {
                    rawMimeType = rawContentType;
                }
            }
            else if (string.Equals(rawContentType, nameof(VideoContentType.Short), StringComparison.OrdinalIgnoreCase))
            {
                videoContentType = VideoContentType.Short;
            }
            else if (string.Equals(rawContentType, nameof(VideoContentType.Video), StringComparison.OrdinalIgnoreCase))
            {
                videoContentType = VideoContentType.Video;
            }
            else
            {
                return (null, videoContentType,
                    "Недопустимый тип контента. Допустимые значения: Video, Short");
            }
        }

        var mimeType = NormalizeContentType(rawMimeType);
        if (mimeType == null)
        {
            return (null, videoContentType,
                "Неподдерживаемый тип видео. Допустимые значения: " +
                string.Join(", ", AllowedVideoContentTypes.Keys));
        }

        return (mimeType, videoContentType, null);
    }

    private static string? NormalizeContentType(string? contentType)
    {
        if (string.IsNullOrWhiteSpace(contentType))
        {
            return null;
        }

        var normalized = contentType.Trim().ToLowerInvariant();
        var separatorIndex = normalized.IndexOf(';');
        if (separatorIndex >= 0)
        {
            normalized = normalized[..separatorIndex].Trim();
        }

        return AllowedVideoContentTypes.ContainsKey(normalized) ? normalized : null;
    }

    private static string BuildStorageKey(Guid videoId) => VideoStorageKeys.Source(videoId);

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];

    private static VideoUploadSummaryResponse ToSummary(VideoUploadSession session) =>
        new()
        {
            Id = session.Id,
            VideoId = session.VideoId,
            Status = session.Status.ToString(),
            FileName = session.FileName,
            FileSize = session.FileSize,
            CreatedAt = session.CreatedAt,
            ExpiresAt = session.ExpiresAt
        };

    private static VideoUploadSessionResponse ToResponse(
        VideoUploadSession session,
        IReadOnlyList<MediaUploadedPart> uploadedParts) =>
        new()
        {
            Id = session.Id,
            VideoId = session.VideoId,
            Status = session.Status.ToString(),
            FileName = session.FileName,
            ContentType = session.ContentType,
            FileSize = session.FileSize,
            PartSize = session.PartSize,
            TotalParts = session.TotalParts,
            CreatedAt = session.CreatedAt,
            ExpiresAt = session.ExpiresAt,
            CompletedAt = session.CompletedAt,
            UploadedParts = uploadedParts
                .OrderBy(part => part.PartNumber)
                .Select(part => new VideoUploadPartResponse
                {
                    PartNumber = part.PartNumber,
                    Size = part.Size
                })
                .ToList()
        };
}
