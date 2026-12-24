using Backend.Application.Common;
using Backend.Application.Helpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Backend.Infrastructure.VideoProcessing;

/// <summary>
/// Фоновый воркер обработки видео: восстанавливает зависшие задания и обрабатывает очередь
/// по одному заданию за раз.
/// </summary>
public sealed class VideoProcessingWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IOptions<VideoProcessingSettings> _settings;
    private readonly ILogger<VideoProcessingWorker> _logger;

    public VideoProcessingWorker(
        IServiceScopeFactory scopeFactory,
        IOptions<VideoProcessingSettings> settings,
        ILogger<VideoProcessingWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _settings = settings;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = _settings.Value;
        var pollDelay = TimeSpan.FromSeconds(Math.Max(1, settings.PollIntervalSeconds));
        var staleThreshold = TimeSpan.FromMinutes(Math.Max(1, settings.StuckJobTimeoutMinutes));

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var helper = scope.ServiceProvider.GetRequiredService<VideoProcessingHelper>();
            helper.CleanupOrphanedTempDirectories();

            var recovered = await helper.RecoverStuckJobsAsync(
                DateTime.UtcNow - staleThreshold,
                stoppingToken);
            if (recovered > 0)
            {
                _logger.LogInformation(
                    "Восстановлено зависших заданий обработки видео: {Count}.",
                    recovered);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            return;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка восстановления заданий обработки видео при запуске.");
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var helper = scope.ServiceProvider.GetRequiredService<VideoProcessingHelper>();

                // Возвращаем в очередь только задания, чей захват протух: активные задания
                // других экземпляров Backend не трогаем.
                await helper.RecoverStuckJobsAsync(DateTime.UtcNow - staleThreshold, stoppingToken);

                var job = await helper.ClaimNextAsync(stoppingToken);
                if (job == null)
                {
                    await Task.Delay(pollDelay, stoppingToken);
                    continue;
                }

                await helper.ProcessJobAsync(job, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Непредвиденная ошибка воркера обработки видео.");
                try
                {
                    await Task.Delay(pollDelay, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }
}
