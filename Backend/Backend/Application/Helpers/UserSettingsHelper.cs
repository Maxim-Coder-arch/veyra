using Backend.Application.Common;
using Backend.Application.Contracts.Settings;
using Backend.Domain.Entities;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Helpers;

public class UserSettingsHelper
{
    public static readonly IReadOnlySet<string> AllowedThemes =
        new HashSet<string>(StringComparer.Ordinal) { UserPreferences.DefaultThemeName, "light" };

    public static readonly IReadOnlySet<string> AllowedLanguages =
        new HashSet<string>(StringComparer.Ordinal) { "ru" };

    public static readonly IReadOnlySet<string> AllowedVideoQualities =
        new HashSet<string>(StringComparer.Ordinal) { "auto", "360p", "480p", "720p", "1080p", "1440p", "2160p" };

    private readonly ApplicationDbContext _context;

    public UserSettingsHelper(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<OperationResult<PrivacySettingsResponse>> GetPrivacyAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (!await UserExistsAsync(userId, cancellationToken))
        {
            return OperationResult<PrivacySettingsResponse>.NotFound();
        }

        var settings = await _context.UserPrivacySettings
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.UserId == userId, cancellationToken)
            ?? UserPrivacySettings.CreateDefault(userId);

        return OperationResult<PrivacySettingsResponse>.Success(ToResponse(settings));
    }

    public Task<OperationResult<PrivacySettingsResponse>> UpdatePrivacyAsync(
        Guid userId,
        UpdatePrivacySettingsRequest request,
        CancellationToken cancellationToken = default) =>
        UserWriteTransaction.RunAsync(_context, userId,
            () => UpdatePrivacyCoreAsync(userId, request, cancellationToken), cancellationToken);

    private async Task<OperationResult<PrivacySettingsResponse>> UpdatePrivacyCoreAsync(
        Guid userId,
        UpdatePrivacySettingsRequest request,
        CancellationToken cancellationToken)
    {
        if (!await UserExistsAsync(userId, cancellationToken))
        {
            return OperationResult<PrivacySettingsResponse>.NotFound();
        }

        var settings = await _context.UserPrivacySettings
            .FirstOrDefaultAsync(s => s.UserId == userId, cancellationToken);

        if (settings == null)
        {
            settings = UserPrivacySettings.CreateDefault(userId);
            _context.UserPrivacySettings.Add(settings);
        }

        if (request.IsProfilePublic is { } isProfilePublic)
        {
            settings.IsProfilePublic = isProfilePublic;
        }

        if (request.IsSubscriptionsPublic is { } isSubscriptionsPublic)
        {
            settings.IsSubscriptionsPublic = isSubscriptionsPublic;
        }

        if (request.IsLikedVideosPublic is { } isLikedVideosPublic)
        {
            settings.IsLikedVideosPublic = isLikedVideosPublic;
        }

        if (request.IsWatchHistoryPublic is { } isWatchHistoryPublic)
        {
            settings.IsWatchHistoryPublic = isWatchHistoryPublic;
        }

        if (request.IsDiscoverable is { } isDiscoverable)
        {
            settings.IsDiscoverable = isDiscoverable;
        }

        await _context.SaveChangesAsync(cancellationToken);

        return OperationResult<PrivacySettingsResponse>.Success(ToResponse(settings));
    }

    public async Task<OperationResult<NotificationSettingsResponse>> GetNotificationsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (!await UserExistsAsync(userId, cancellationToken))
        {
            return OperationResult<NotificationSettingsResponse>.NotFound();
        }

        var settings = await _context.UserNotificationSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.UserId == userId, cancellationToken)
            ?? UserNotificationSettings.CreateDefault(userId);

        return OperationResult<NotificationSettingsResponse>.Success(ToResponse(settings));
    }

    public Task<OperationResult<NotificationSettingsResponse>> UpdateNotificationsAsync(
        Guid userId,
        UpdateNotificationSettingsRequest request,
        CancellationToken cancellationToken = default) =>
        UserWriteTransaction.RunAsync(_context, userId,
            () => UpdateNotificationsCoreAsync(userId, request, cancellationToken), cancellationToken);

    private async Task<OperationResult<NotificationSettingsResponse>> UpdateNotificationsCoreAsync(
        Guid userId,
        UpdateNotificationSettingsRequest request,
        CancellationToken cancellationToken)
    {
        if (!await UserExistsAsync(userId, cancellationToken))
        {
            return OperationResult<NotificationSettingsResponse>.NotFound();
        }

        var settings = await _context.UserNotificationSettings
            .FirstOrDefaultAsync(s => s.UserId == userId, cancellationToken);

        if (settings == null)
        {
            settings = UserNotificationSettings.CreateDefault(userId);
            _context.UserNotificationSettings.Add(settings);
        }

        if (request.NewVideosFromSubscriptions is { } newVideos)
        {
            settings.NewVideosFromSubscriptions = newVideos;
        }

        if (request.CommentReplies is { } commentReplies)
        {
            settings.CommentReplies = commentReplies;
        }

        if (request.Mentions is { } mentions)
        {
            settings.Mentions = mentions;
        }

        if (request.NewSubscribers is { } newSubscribers)
        {
            settings.NewSubscribers = newSubscribers;
        }

        if (request.LiveStreamStarted is { } liveStreamStarted)
        {
            settings.LiveStreamStarted = liveStreamStarted;
        }

        if (request.SystemNotifications is { } systemNotifications)
        {
            settings.SystemNotifications = systemNotifications;
        }

        if (request.InAppNotifications is { } inAppNotifications)
        {
            settings.InAppNotifications = inAppNotifications;
        }

        if (request.EmailNotifications is { } emailNotifications)
        {
            settings.EmailNotifications = emailNotifications;
        }

        await _context.SaveChangesAsync(cancellationToken);

        return OperationResult<NotificationSettingsResponse>.Success(ToResponse(settings));
    }

    public async Task<OperationResult<UserPreferencesResponse>> GetPreferencesAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (!await UserExistsAsync(userId, cancellationToken))
        {
            return OperationResult<UserPreferencesResponse>.NotFound();
        }

        var preferences = await _context.UserPreferences
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken)
            ?? UserPreferences.CreateDefault(userId);

        return OperationResult<UserPreferencesResponse>.Success(ToResponse(preferences));
    }

    public Task<OperationResult<UserPreferencesResponse>> UpdatePreferencesAsync(
        Guid userId,
        UpdateUserPreferencesRequest request,
        CancellationToken cancellationToken = default) =>
        UserWriteTransaction.RunAsync(_context, userId,
            () => UpdatePreferencesCoreAsync(userId, request, cancellationToken), cancellationToken);

    private async Task<OperationResult<UserPreferencesResponse>> UpdatePreferencesCoreAsync(
        Guid userId,
        UpdateUserPreferencesRequest request,
        CancellationToken cancellationToken)
    {
        var theme = request.Theme?.Trim().ToLowerInvariant();
        if (theme != null && !AllowedThemes.Contains(theme))
        {
            return OperationResult<UserPreferencesResponse>.BadRequest(
                $"Недопустимая тема. Допустимые значения: {string.Join(", ", AllowedThemes)}");
        }

        var language = request.Language?.Trim().ToLowerInvariant();
        if (language != null && !AllowedLanguages.Contains(language))
        {
            return OperationResult<UserPreferencesResponse>.BadRequest(
                $"Недопустимый язык. Допустимые значения: {string.Join(", ", AllowedLanguages)}");
        }

        var quality = request.DefaultVideoQuality?.Trim().ToLowerInvariant();
        if (quality != null && !AllowedVideoQualities.Contains(quality))
        {
            return OperationResult<UserPreferencesResponse>.BadRequest(
                $"Недопустимое качество видео. Допустимые значения: {string.Join(", ", AllowedVideoQualities)}");
        }

        if (!await UserExistsAsync(userId, cancellationToken))
        {
            return OperationResult<UserPreferencesResponse>.NotFound();
        }

        var preferences = await _context.UserPreferences
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);

        if (preferences == null)
        {
            preferences = UserPreferences.CreateDefault(userId);
            _context.UserPreferences.Add(preferences);
        }

        if (theme != null)
        {
            preferences.Theme = theme;
        }

        if (language != null)
        {
            preferences.Language = language;
        }

        if (request.ReduceMotion is { } reduceMotion)
        {
            preferences.ReduceMotion = reduceMotion;
        }

        if (request.AutoplayNextVideo is { } autoplayNextVideo)
        {
            preferences.AutoplayNextVideo = autoplayNextVideo;
        }

        if (request.AutoplayPreviews is { } autoplayPreviews)
        {
            preferences.AutoplayPreviews = autoplayPreviews;
        }

        if (quality != null)
        {
            preferences.DefaultVideoQuality = quality;
        }

        if (request.DefaultSubtitlesEnabled is { } subtitlesEnabled)
        {
            preferences.DefaultSubtitlesEnabled = subtitlesEnabled;
        }

        if (request.PreviewSoundEnabled is { } previewSoundEnabled)
        {
            preferences.PreviewSoundEnabled = previewSoundEnabled;
        }

        await _context.SaveChangesAsync(cancellationToken);

        return OperationResult<UserPreferencesResponse>.Success(ToResponse(preferences));
    }

    private Task<bool> UserExistsAsync(Guid userId, CancellationToken cancellationToken)
    {
        return _context.User.AsNoTracking().AnyAsync(u => u.Id == userId && u.Status == Backend.Domain.Enums.UserStatus.Active, cancellationToken);
    }

    private static PrivacySettingsResponse ToResponse(UserPrivacySettings settings) => new()
    {
        IsProfilePublic = settings.IsProfilePublic,
        IsSubscriptionsPublic = settings.IsSubscriptionsPublic,
        IsLikedVideosPublic = settings.IsLikedVideosPublic,
        IsWatchHistoryPublic = settings.IsWatchHistoryPublic,
        IsDiscoverable = settings.IsDiscoverable
    };

    private static NotificationSettingsResponse ToResponse(UserNotificationSettings settings) => new()
    {
        NewVideosFromSubscriptions = settings.NewVideosFromSubscriptions,
        CommentReplies = settings.CommentReplies,
        Mentions = settings.Mentions,
        NewSubscribers = settings.NewSubscribers,
        LiveStreamStarted = settings.LiveStreamStarted,
        SystemNotifications = settings.SystemNotifications,
        InAppNotifications = settings.InAppNotifications,
        EmailNotifications = settings.EmailNotifications
    };

    private static UserPreferencesResponse ToResponse(UserPreferences preferences) => new()
    {
        Theme = AllowedThemes.Contains(preferences.Theme) ? preferences.Theme : UserPreferences.DefaultThemeName,
        Language = preferences.Language,
        ReduceMotion = preferences.ReduceMotion,
        AutoplayNextVideo = preferences.AutoplayNextVideo,
        AutoplayPreviews = preferences.AutoplayPreviews,
        DefaultVideoQuality = preferences.DefaultVideoQuality,
        DefaultSubtitlesEnabled = preferences.DefaultSubtitlesEnabled,
        PreviewSoundEnabled = preferences.PreviewSoundEnabled
    };
}
