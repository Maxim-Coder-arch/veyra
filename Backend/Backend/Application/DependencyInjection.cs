using Backend.Application.Helpers;
using Backend.Application.Notifications;
using Backend.Application.Studio;
using Backend.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace Backend.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

        services.AddScoped<AccountHelper>();
        services.AddScoped<AuthHelper>();
        services.AddScoped<CategoryHelper>();
        services.AddScoped<ChannelHelper>();
        services.AddScoped<CommentHelper>();
        services.AddScoped<CommentReactionHelper>();
        services.AddScoped<ChannelSubscriptionHelper>();
        services.AddScoped<VideoWatchHelper>();
        services.AddScoped<VideoRelatedHelper>();
        services.AddScoped<UserHelper>();
        services.AddScoped<UserLibraryHelper>();
        services.AddScoped<UserProfileHelper>();
        services.AddScoped<UserSettingsHelper>();
        services.AddScoped<NotificationPublisher>();
        services.AddScoped<NotificationInbox>();
        services.AddScoped<StudioContentService>();
        services.AddScoped<StudioAnalyticsService>();
        services.AddScoped<StudioAudienceService>();
        services.AddScoped<StudioReachService>();
        services.AddScoped<StudioPublicationAnalyticsService>();
        services.AddScoped<StudioCommentsService>();
        services.AddScoped<StudioDiscussionService>();
        services.AddScoped<VideoHelper>();
        services.AddScoped<VideoFeedHelper>();
        services.AddSingleton<Search.SearchContinuations>();
        services.AddScoped<Search.SearchService>();
        services.AddScoped<Search.SearchSuggestions>();
        services.AddScoped<Search.SearchActivity>();
        services.AddScoped<Search.SearchHistory>();
        services.AddScoped<VideoViewHelper>();
        services.AddScoped<VideoStatsHelper>();
        services.AddScoped<VideoThumbnailHelper>();
        services.AddScoped<VideoReactionHelper>();
        services.AddScoped<VideoUploadHelper>();
        services.AddScoped<VideoProcessingHelper>();
        services.AddScoped<VideoPlaybackHelper>();

        return services;
    }
}
