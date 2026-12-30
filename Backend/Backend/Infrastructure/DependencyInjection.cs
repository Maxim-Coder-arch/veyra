using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Amazon.S3;
using Backend.Application.Common;
using Backend.Application.Interfaces;
using Backend.Application.Trending;
using Backend.Infrastructure.Authentication;
using Backend.Infrastructure.Email;
using Backend.Infrastructure.Notifications;
using Backend.Infrastructure.MediaStorage;
using Backend.Infrastructure.Persistence;
using Backend.Infrastructure.VideoProcessing;
using Backend.Infrastructure.VideoStats;
using Backend.Infrastructure.Trending;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Backend.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(
                configuration.GetConnectionString("DefaultConnection"),
                npgsql => npgsql.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(5),
                    errorCodesToAdd: null)));

        var jwtSection = configuration.GetSection(JwtSettings.SectionName);
        var jwtSettings = jwtSection.Get<JwtSettings>() ?? new JwtSettings();

        if (string.IsNullOrWhiteSpace(jwtSettings.Key) || Encoding.UTF8.GetByteCount(jwtSettings.Key) < 32)
        {
            throw new InvalidOperationException(
                "Jwt:Key is not configured. Set the Jwt__Key environment variable or use user secrets with a key of at least 32 bytes.");
        }

        services.Configure<JwtSettings>(jwtSection);
        services.AddScoped<Application.Search.ISearchProvider, Search.PostgresSearchProvider>();
        services.AddScoped<Application.Search.ISearchTitles, Search.PostgresSearchTitles>();
        services.AddScoped<Application.Search.ISearchHistoryStore, Search.PostgresSearchHistory>();
        services.AddScoped<Application.Search.ISearchStatistics, Search.PostgresSearchStatistics>();
        services.AddScoped<ITokenService, JwtTokenService>();
        services.AddScoped<ISessionValidator, SessionValidator>();

        services.Configure<SmtpSettings>(configuration.GetSection(SmtpSettings.SectionName));
        services.AddScoped<IEmailSender, SmtpEmailSender>();
        services.AddScoped<NotificationEmailDispatcher>();
        if (configuration.GetValue("Notifications:EmailWorkerEnabled", true) &&
            configuration.GetSection(SmtpSettings.SectionName).Get<SmtpSettings>() is { IsConfigured: true })
        {
            services.AddHostedService<NotificationEmailWorker>();
        }

        var videoProcessingSection = configuration.GetSection(VideoProcessingSettings.SectionName);
        var videoProcessingSettings = videoProcessingSection.Get<VideoProcessingSettings>() ?? new VideoProcessingSettings();
        services.Configure<VideoProcessingSettings>(videoProcessingSection);
        services.Configure<PlaybackSettings>(configuration.GetSection(PlaybackSettings.SectionName));
        services.Configure<FeedSettings>(configuration.GetSection(FeedSettings.SectionName));
        var videoStatsSection = configuration.GetSection(VideoStatsSettings.SectionName);
        var videoStatsSettings = videoStatsSection.Get<VideoStatsSettings>() ?? new VideoStatsSettings();
        services.Configure<VideoStatsSettings>(videoStatsSection);
        services.AddScoped<IVideoProcessor, FFmpegVideoProcessor>();
        var trendingSection = configuration.GetSection(TrendingSettings.SectionName);
        services.Configure<TrendingSettings>(trendingSection);
        services.AddScoped<TrendingMetrics>();
        services.AddScoped<TrendingPublisher>();
        services.AddScoped<TrendingReadService>();
        if (trendingSection.Get<TrendingSettings>()?.Enabled ?? true)
        {
            services.AddHostedService<TrendingWorker>();
        }

        if (videoProcessingSettings.Enabled)
        {
            services.AddHostedService<VideoProcessingWorker>();
        }

        if (videoStatsSettings.Enabled)
        {
            services.AddHostedService<VideoStatsRecalculationWorker>();
        }

        var mediaStorageSettings = configuration
            .GetSection(MediaStorageSettings.SectionName)
            .Get<MediaStorageSettings>() ?? new MediaStorageSettings();
        mediaStorageSettings.Validate();

        if (mediaStorageSettings.ResolveProvider() == MediaStorageProvider.S3)
        {
            services.AddSingleton<IAmazonS3>(_ => S3MediaStorage.CreateClient(mediaStorageSettings.S3));
            services.AddSingleton<IMediaStorage>(sp =>
                new S3MediaStorage(sp.GetRequiredService<IAmazonS3>(), mediaStorageSettings.S3));
        }
        else
        {
            services.AddSingleton<IMediaStorage>(_ => new LocalMediaStorage(mediaStorageSettings.Local));
        }

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtSettings.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwtSettings.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Key)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = JwtRegisteredClaimNames.UniqueName,
                    RoleClaimType = ClaimTypes.Role
                };

                // Access-токен привязан к сессии через claim sid (ID refresh-токена).
                // Если сессия отозвана (logout, смена пароля, отзыв других сессий),
                // токен перестаёт приниматься сразу, не дожидаясь истечения срока действия.
                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async context =>
                    {
                        var principal = context.Principal;
                        var userIdValue = principal?.FindFirstValue(JwtRegisteredClaimNames.Sub);
                        var sessionIdValue = principal?.FindFirstValue(JwtTokenService.SessionClaimName);

                        if (!Guid.TryParse(userIdValue, out var userId) ||
                            !Guid.TryParse(sessionIdValue, out var sessionId))
                        {
                            context.Fail("Session information is missing.");
                            return;
                        }

                        var validator = context.HttpContext.RequestServices
                            .GetRequiredService<ISessionValidator>();

                        var requestAborted = context.HttpContext.RequestAborted;
                        if (requestAborted.IsCancellationRequested)
                        {
                            context.Fail("Request has been aborted.");
                            return;
                        }

                        bool isActive;
                        try
                        {
                            isActive = await validator.IsSessionActiveAsync(
                                userId,
                                sessionId,
                                requestAborted);
                        }
                        catch (OperationCanceledException) when (requestAborted.IsCancellationRequested)
                        {
                            // Клиент отменил запрос (уход со страницы, повторный запрос): это не ошибка
                            // аутентификации, не пропускаем отмену наружу как исключение обработки токена.
                            context.Fail("Request has been aborted.");
                            return;
                        }

                        if (!isActive)
                        {
                            context.Fail("Session has been revoked.");
                        }
                    }
                };
            });

        services.AddAuthorization();

        return services;
    }
}
