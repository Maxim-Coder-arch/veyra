using System.Text;
using System.Text.RegularExpressions;
using Backend.Application.Common;
using Backend.Application.Contracts.Videos;
using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Backend.Application.Helpers;

/// <summary>
/// Воспроизведение HLS через Backend: создание временной playback-сессии, проверка прав,
/// переписывание master/вложенных плейлистов и подписание сегментов временными S3-ссылками.
/// </summary>
public class VideoPlaybackHelper
{
    private static readonly Regex QualityPattern = new(
        "^[a-z0-9]{1,16}$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex VariantUriPattern = new(
        "^([a-z0-9]{1,16})/playlist\\.m3u8$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex SegmentPattern = new(
        "^[A-Za-z0-9][A-Za-z0-9._-]{0,120}\\.ts$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private readonly ApplicationDbContext _context;
    private readonly VideoHelper _videoHelper;
    private readonly IMediaStorage _mediaStorage;
    private readonly IOptions<PlaybackSettings> _settings;
    private readonly ILogger<VideoPlaybackHelper> _logger;

    public VideoPlaybackHelper(
        ApplicationDbContext context,
        VideoHelper videoHelper,
        IMediaStorage mediaStorage,
        IOptions<PlaybackSettings> settings,
        ILogger<VideoPlaybackHelper> logger)
    {
        _context = context;
        _videoHelper = videoHelper;
        _mediaStorage = mediaStorage;
        _settings = settings;
        _logger = logger;
    }

    public async Task<OperationResult<PlaybackSessionResponse>> CreateSessionAsync(
        Guid videoId,
        Guid? viewerId,
        VideoViewSource? source = null,
        CancellationToken cancellationToken = default,
        Guid? anonymousViewerId = null)
    {
        var resolvedSource = source ?? VideoViewSource.Direct;
        if (!Enum.IsDefined(resolvedSource) || resolvedSource == VideoViewSource.Unknown)
        {
            return OperationResult<PlaybackSessionResponse>.BadRequest("Недопустимый источник просмотра");
        }

        var video = await _videoHelper.AccessibleVideos(viewerId)
            .Where(item => item.Id == videoId)
            .Select(item => new { item.Id, item.Status })
            .FirstOrDefaultAsync(cancellationToken);

        if (video == null || video.Status != VideoStatus.Ready)
        {
            return OperationResult<PlaybackSessionResponse>.NotFound("Видео недоступно для воспроизведения");
        }

        var now = DateTime.UtcNow;
        var lifetime = TimeSpan.FromMinutes(Math.Max(1, _settings.Value.SessionLifetimeMinutes));
        var session = new VideoPlaybackSession
        {
            Id = Guid.NewGuid(),
            VideoId = videoId,
            UserId = viewerId,
            AnonymousViewerId = viewerId == null ? anonymousViewerId : null,
            Source = resolvedSource,
            CreatedAt = now,
            ExpiresAt = now.Add(lifetime)
        };

        var preferences = viewerId is { } userId
            ? await _context.UserPreferences.AsNoTracking().FirstOrDefaultAsync(item => item.UserId == userId, cancellationToken)
            : null;
        preferences ??= new UserPreferences();
        int? initialHeight = null;
        if (preferences.DefaultVideoQuality.EndsWith('p') &&
            int.TryParse(preferences.DefaultVideoQuality.AsSpan(0, preferences.DefaultVideoQuality.Length - 1), out var requestedHeight))
        {
            initialHeight = await _context.VideoVariants
                .Where(variant => variant.VideoId == videoId && variant.Format == VideoVariantFormat.Hls &&
                    variant.Height > 0 && variant.Height <= requestedHeight)
                .MaxAsync(variant => (int?)variant.Height, cancellationToken);
        }

        _context.VideoPlaybackSessions.Add(session);
        await _context.SaveChangesAsync(cancellationToken);

        return OperationResult<PlaybackSessionResponse>.Created(new PlaybackSessionResponse
        {
            SessionId = session.Id,
            VideoId = videoId,
            MasterPlaylistUrl = $"/api/videos/{videoId}/playback/{session.Id}/master.m3u8",
            ExpiresAt = session.ExpiresAt,
            Preferences = new(preferences.Language, preferences.DefaultVideoQuality, initialHeight,
                preferences.DefaultSubtitlesEnabled, preferences.AutoplayNextVideo)
        });
    }

    public async Task<OperationResult<string>> GetMasterPlaylistAsync(
        Guid videoId,
        Guid sessionId,
        CancellationToken cancellationToken = default)
    {
        var sessionResult = await ValidateSessionAsync(videoId, sessionId, cancellationToken);
        if (!sessionResult.IsSuccess || sessionResult.Data == null)
        {
            return ToTextResult(sessionResult);
        }

        var masterKey = VideoStorageKeys.MasterPlaylist(videoId);
        string? masterText;
        try
        {
            masterText = await ReadTextAsync(masterKey, cancellationToken);
        }
        catch (MediaStorageException ex)
        {
            _logger.LogWarning(ex, "Хранилище недоступно при чтении master-плейлиста видео {VideoId}.", videoId);
            return OperationResult<string>.ServiceUnavailable("Хранилище временно недоступно");
        }

        if (masterText == null)
        {
            return OperationResult<string>.NotFound("Плейлист видео не найден");
        }

        var variantKeys = await _context.VideoVariants
            .AsNoTracking()
            .Where(variant => variant.VideoId == videoId && variant.Format == VideoVariantFormat.Hls)
            .Select(variant => variant.FileKey)
            .ToListAsync(cancellationToken);

        var allowedQualities = new HashSet<string>(StringComparer.Ordinal);
        var hlsPrefix = VideoStorageKeys.HlsRoot(videoId) + "/";
        foreach (var key in variantKeys)
        {
            if (!key.StartsWith(hlsPrefix, StringComparison.Ordinal))
            {
                continue;
            }

            var rest = key[hlsPrefix.Length..];
            const string playlistSuffix = "/playlist.m3u8";
            if (!rest.EndsWith(playlistSuffix, StringComparison.Ordinal))
            {
                continue;
            }

            var quality = rest[..^playlistSuffix.Length];
            if (QualityPattern.IsMatch(quality))
            {
                allowedQualities.Add(quality);
            }
        }

        var lines = SplitLines(masterText);
        var rewritten = new List<string>(lines.Count);
        var hasVariant = false;

        foreach (var line in lines)
        {
            var trimmed = line.Trim();
            if (trimmed.Length == 0 || trimmed.StartsWith('#'))
            {
                rewritten.Add(trimmed);
                continue;
            }

            var match = VariantUriPattern.Match(trimmed);
            if (!match.Success || !allowedQualities.Contains(match.Groups[1].Value))
            {
                return OperationResult<string>.ServiceUnavailable(
                    "Плейлист содержит некорректную ссылку на вариант видео");
            }

            hasVariant = true;
            // Ссылка остаётся относительной: плеер разрешит её относительно URL master-плейлиста Backend.
            rewritten.Add($"{match.Groups[1].Value}/playlist.m3u8");
        }

        if (!hasVariant)
        {
            return OperationResult<string>.ServiceUnavailable("Плейлист не содержит вариантов видео");
        }

        return OperationResult<string>.Success(string.Join('\n', rewritten));
    }

    public async Task<OperationResult<string>> GetVariantPlaylistAsync(
        Guid videoId,
        Guid sessionId,
        string quality,
        CancellationToken cancellationToken = default)
    {
        var sessionResult = await ValidateSessionAsync(videoId, sessionId, cancellationToken);
        if (!sessionResult.IsSuccess || sessionResult.Data == null)
        {
            return ToTextResult(sessionResult);
        }

        if (string.IsNullOrEmpty(quality) || !QualityPattern.IsMatch(quality))
        {
            return OperationResult<string>.NotFound("Вариант видео не найден");
        }

        var playlistKey = VideoStorageKeys.VariantPlaylist(videoId, quality);
        var variantExists = await _context.VideoVariants
            .AsNoTracking()
            .AnyAsync(
                variant => variant.VideoId == videoId &&
                           variant.Format == VideoVariantFormat.Hls &&
                           variant.FileKey == playlistKey,
                cancellationToken);

        if (!variantExists)
        {
            return OperationResult<string>.NotFound("Вариант видео не найден");
        }

        string? playlistText;
        try
        {
            playlistText = await ReadTextAsync(playlistKey, cancellationToken);
        }
        catch (MediaStorageException ex)
        {
            _logger.LogWarning(ex, "Хранилище недоступно при чтении плейлиста {Key}.", playlistKey);
            return OperationResult<string>.ServiceUnavailable("Хранилище временно недоступно");
        }

        if (playlistText == null)
        {
            return OperationResult<string>.NotFound("Плейлист видео не найден");
        }

        var segmentLifetime = ResolveSegmentLifetime(sessionResult.Data);
        if (segmentLifetime == null)
        {
            return OperationResult<string>.NotFound("Сессия воспроизведения истекла");
        }

        var directory = VideoStorageKeys.VariantDirectory(videoId, quality);
        var lines = SplitLines(playlistText);

        for (var index = 0; index < lines.Count; index++)
        {
            var trimmed = lines[index].Trim();
            if (trimmed.Length == 0 || trimmed.StartsWith('#'))
            {
                continue;
            }

            if (!SegmentPattern.IsMatch(trimmed) || trimmed.Contains("..", StringComparison.Ordinal))
            {
                return OperationResult<string>.ServiceUnavailable(
                    "Плейлист содержит некорректную ссылку на сегмент");
            }

            MediaReadUrl? readUrl;
            try
            {
                readUrl = await _mediaStorage.GetReadUrlAsync(
                    $"{directory}/{trimmed}",
                    segmentLifetime.Value,
                    cancellationToken);
            }
            catch (MediaStorageException ex)
            {
                _logger.LogWarning(ex, "Хранилище недоступно при подписании сегмента {Key}.", $"{directory}/{trimmed}");
                return OperationResult<string>.ServiceUnavailable("Хранилище временно недоступно");
            }

            if (readUrl == null)
            {
                return OperationResult<string>.ServiceUnavailable(
                    "Хранилище не поддерживает временные ссылки на сегменты");
            }

            lines[index] = readUrl.Url.AbsoluteUri;
        }

        return OperationResult<string>.Success(string.Join('\n', lines));
    }

    private async Task<OperationResult<VideoPlaybackSession>> ValidateSessionAsync(
        Guid videoId,
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        var session = await _context.VideoPlaybackSessions
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == sessionId, cancellationToken);

        if (session == null || session.VideoId != videoId)
        {
            return OperationResult<VideoPlaybackSession>.NotFound("Сессия воспроизведения не найдена");
        }

        if (session.ExpiresAt <= DateTime.UtcNow)
        {
            return OperationResult<VideoPlaybackSession>.NotFound("Сессия воспроизведения истекла");
        }

        // Права проверяются на каждый запрос: смена видимости, статуса или удаление видео
        // должны сразу отзывать доступ по ранее созданной сессии.
        var accessible = await _videoHelper.AccessibleVideos(session.UserId)
            .AnyAsync(
                video => video.Id == videoId && video.Status == VideoStatus.Ready,
                cancellationToken);

        if (!accessible)
        {
            return OperationResult<VideoPlaybackSession>.NotFound("Доступ к видео отозван");
        }

        return OperationResult<VideoPlaybackSession>.Success(session);
    }

    private TimeSpan? ResolveSegmentLifetime(VideoPlaybackSession session)
    {
        var remaining = session.ExpiresAt - DateTime.UtcNow;
        if (remaining <= TimeSpan.Zero)
        {
            return null;
        }

        var configured = TimeSpan.FromMinutes(Math.Max(1, _settings.Value.SegmentUrlLifetimeMinutes));
        var lifetime = remaining < configured ? remaining : configured;
        return lifetime < TimeSpan.FromSeconds(1) ? TimeSpan.FromSeconds(1) : lifetime;
    }

    private async Task<string?> ReadTextAsync(string key, CancellationToken cancellationToken)
    {
        var file = await _mediaStorage.OpenReadAsync(key, cancellationToken);
        if (file == null)
        {
            return null;
        }

        await using (file)
        {
            using var reader = new StreamReader(file.Content, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            return await reader.ReadToEndAsync(cancellationToken);
        }
    }

    private static List<string> SplitLines(string text) =>
        text.Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Split('\n')
            .ToList();

    private static OperationResult<string> ToTextResult(OperationResult result) => result.Status switch
    {
        OperationStatus.NotFound => OperationResult<string>.NotFound(result.Message),
        OperationStatus.BadRequest => OperationResult<string>.BadRequest(result.Message ?? "Некорректный запрос"),
        OperationStatus.Conflict => OperationResult<string>.Conflict(result.Message ?? "Конфликт"),
        OperationStatus.ServiceUnavailable => OperationResult<string>.ServiceUnavailable(
            result.Message ?? "Сервис временно недоступен"),
        _ => OperationResult<string>.NotFound(result.Message)
    };
}
