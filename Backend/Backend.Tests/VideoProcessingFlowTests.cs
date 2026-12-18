using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Backend.Application.Common;
using Backend.Application.Helpers;
using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Backend.Infrastructure.VideoProcessing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Backend.Tests;

public partial class VideoUploadFlowTests
{
    private const string ValidMasterPlaylist =
        "#EXTM3U\n#EXT-X-VERSION:3\n" +
        "#EXT-X-STREAM-INF:BANDWIDTH=2928000,RESOLUTION=1280x720\n720p/playlist.m3u8\n" +
        "#EXT-X-STREAM-INF:BANDWIDTH=1328000,RESOLUTION=854x480\n480p/playlist.m3u8\n";

    private const string ValidVariantPlaylist =
        "#EXTM3U\n#EXT-X-VERSION:3\n#EXT-X-TARGETDURATION:6\n" +
        "#EXTINF:6.0,\nsegment_000.ts\n#EXTINF:6.0,\nsegment_001.ts\n#EXT-X-ENDLIST\n";

    [Fact]
    public async Task Processing_Success_Creates_Hls_Thumbnail_And_Removes_Original()
    {
        await using var baseFactory = new AuthApiFactory();
        var storage = new InMemoryMediaStorage();
        var processor = new FakeVideoProcessor();
        await using var factory = WithStorageAndProcessor(baseFactory, storage, processor);
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "processingok");
        var categoryId = await AddCategoryAsync(factory);
        var session = await UploadAndCompleteAsync(factory, client, storage, owner.AccessToken, categoryId);
        var sourceBytes = Encoding.UTF8.GetBytes("fake-source-video-bytes");
        await storage.SaveAsync(session.StorageKey, new MemoryStream(sourceBytes), "video/mp4");

        var job = await ClaimAndProcessNextAsync(factory);

        Assert.NotNull(job);
        Assert.Equal(session.VideoId, job.VideoId);
        Assert.Equal(1, processor.Calls);
        Assert.Single(processor.InputContents);
        Assert.Equal(sourceBytes, processor.InputContents[0]);
        Assert.False(File.Exists(processor.InputPaths[0]));

        var videoId = session.VideoId;
        Assert.False(storage.Contains(session.StorageKey));
        Assert.True(storage.Contains(VideoStorageKeys.MasterPlaylist(videoId)));
        Assert.True(storage.Contains(VideoStorageKeys.VariantPlaylist(videoId, "720p")));
        Assert.True(storage.Contains($"{VideoStorageKeys.VariantDirectory(videoId, "720p")}/segment_000.ts"));
        Assert.True(storage.Contains($"{VideoStorageKeys.VariantDirectory(videoId, "480p")}/segment_001.ts"));
        Assert.True(storage.Contains(VideoStorageKeys.Thumbnail(videoId)));
        Assert.Equal("application/vnd.apple.mpegurl", storage.GetContentType(VideoStorageKeys.MasterPlaylist(videoId)));
        Assert.Equal("video/mp2t", storage.GetContentType($"{VideoStorageKeys.VariantDirectory(videoId, "720p")}/segment_000.ts"));
        Assert.Equal("image/jpeg", storage.GetContentType(VideoStorageKeys.Thumbnail(videoId)));

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var video = await db.Videos.SingleAsync(item => item.Id == videoId);
            Assert.Equal(VideoStatus.Ready, video.Status);
            Assert.Equal(1280, video.Width);
            Assert.Equal(720, video.Height);
            Assert.Equal(12, video.DurationSeconds);
            Assert.Equal(VideoStorageKeys.Thumbnail(videoId), video.GeneratedThumbnailKey);
            Assert.Null(video.OriginalFileKey);

            var variants = await db.VideoVariants
                .Where(item => item.VideoId == videoId)
                .OrderByDescending(item => item.Height)
                .ToListAsync();
            Assert.Equal(2, variants.Count);
            Assert.All(variants, variant =>
            {
                Assert.Equal(VideoVariantFormat.Hls, variant.Format);
                Assert.Equal("h264", variant.Codec);
                Assert.True(variant.FileSizeBytes > 0);
            });
            Assert.Equal(720, variants[0].Height);
            Assert.Equal(1280, variants[0].Width);
            Assert.Equal(2800, variants[0].BitrateKbps);
            Assert.Equal(VideoStorageKeys.VariantPlaylist(videoId, "720p"), variants[0].FileKey);
            Assert.Equal(480, variants[1].Height);
            Assert.Equal(854, variants[1].Width);
            Assert.Equal(1200, variants[1].BitrateKbps);
            Assert.Equal(VideoStorageKeys.VariantPlaylist(videoId, "480p"), variants[1].FileKey);

            var storedJob = await db.VideoProcessingJobs.SingleAsync(item => item.VideoId == videoId);
            Assert.Equal(VideoProcessingStatus.Completed, storedJob.Status);
            Assert.Equal(1, storedJob.Attempts);
            Assert.NotNull(storedJob.CompletedAt);
            Assert.Null(storedJob.ErrorMessage);
        }

        var thumbnail = await SendAuthorizedAsync(client, HttpMethod.Get, $"/api/videos/{videoId}/thumbnail", owner.AccessToken);
        Assert.Equal(HttpStatusCode.OK, thumbnail.StatusCode);
        Assert.Equal("image/jpeg", thumbnail.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Processing_Failure_Keeps_Original_And_Fails_After_MaxAttempts()
    {
        await using var baseFactory = new AuthApiFactory();
        var storage = new InMemoryMediaStorage();
        var processor = new FakeVideoProcessor
        {
            FailuresRemaining = 1,
            ExceptionToThrow = new VideoProcessingException("FFmpeg завершился с ошибкой.")
        };
        await using var factory = WithStorageAndProcessor(
            baseFactory,
            storage,
            processor,
            configureProcessing: settings => settings.MaxAttempts = 1);
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "processingfail");
        var categoryId = await AddCategoryAsync(factory);
        var session = await UploadAndCompleteAsync(factory, client, storage, owner.AccessToken, categoryId);
        await storage.SaveAsync(session.StorageKey, new MemoryStream(new byte[] { 1, 2, 3 }), "video/mp4");

        var job = await ClaimAndProcessNextAsync(factory);
        Assert.NotNull(job);
        Assert.Equal(1, processor.Calls);
        Assert.False(File.Exists(processor.InputPaths[0]));

        var videoId = session.VideoId;
        Assert.True(storage.Contains(session.StorageKey));
        Assert.DoesNotContain(storage.Objects.Keys, key => key.Contains("/hls/", StringComparison.Ordinal));
        Assert.DoesNotContain(storage.Objects.Keys, key => key.Contains("/thumbnails/", StringComparison.Ordinal));

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var video = await db.Videos.SingleAsync(item => item.Id == videoId);
        Assert.Equal(VideoStatus.Failed, video.Status);
        Assert.Equal(session.StorageKey, video.OriginalFileKey);
        Assert.Null(video.GeneratedThumbnailKey);
        Assert.Empty(await db.VideoVariants.Where(item => item.VideoId == videoId).ToListAsync());

        var storedJob = await db.VideoProcessingJobs.SingleAsync(item => item.VideoId == videoId);
        Assert.Equal(VideoProcessingStatus.Failed, storedJob.Status);
        Assert.Equal(1, storedJob.Attempts);
        Assert.NotNull(storedJob.CompletedAt);
        Assert.Contains("FFmpeg", storedJob.ErrorMessage);
    }

    [Fact]
    public async Task Processing_Retries_After_Failure_And_Does_Not_Duplicate_Results()
    {
        await using var baseFactory = new AuthApiFactory();
        var storage = new InMemoryMediaStorage();
        var processor = new FakeVideoProcessor { FailuresRemaining = 1 };
        await using var factory = WithStorageAndProcessor(
            baseFactory,
            storage,
            processor,
            configureProcessing: settings => settings.MaxAttempts = 2);
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "processingretry");
        var categoryId = await AddCategoryAsync(factory);
        var session = await UploadAndCompleteAsync(factory, client, storage, owner.AccessToken, categoryId);
        var sourceBytes = Encoding.UTF8.GetBytes("retry-source");
        await storage.SaveAsync(session.StorageKey, new MemoryStream(sourceBytes), "video/mp4");
        var videoId = session.VideoId;

        var firstJob = await ClaimAndProcessNextAsync(factory);
        Assert.NotNull(firstJob);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var video = await db.Videos.SingleAsync(item => item.Id == videoId);
            Assert.Equal(VideoStatus.Processing, video.Status);
            Assert.Equal(session.StorageKey, video.OriginalFileKey);
            Assert.True(storage.Contains(session.StorageKey));

            var job = await db.VideoProcessingJobs.SingleAsync(item => item.VideoId == videoId);
            Assert.Equal(VideoProcessingStatus.Pending, job.Status);
            Assert.Equal(1, job.Attempts);
            Assert.Null(job.StartedAt);
            Assert.Null(job.LockedAt);
            Assert.Null(job.CompletedAt);
        }

        var secondJob = await ClaimAndProcessNextAsync(factory);
        Assert.NotNull(secondJob);
        Assert.Equal(2, processor.Calls);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var video = await db.Videos.SingleAsync(item => item.Id == videoId);
            Assert.Equal(VideoStatus.Ready, video.Status);
            Assert.Null(video.OriginalFileKey);

            var job = await db.VideoProcessingJobs.SingleAsync(item => item.VideoId == videoId);
            Assert.Equal(VideoProcessingStatus.Completed, job.Status);
            Assert.Equal(2, job.Attempts);

            var variants = await db.VideoVariants.Where(item => item.VideoId == videoId).ToListAsync();
            Assert.Equal(2, variants.Count);
        }

        // Повторная обработка того же видео не создаёт дубликаты вариантов и файлов.
        await storage.SaveAsync(session.StorageKey, new MemoryStream(sourceBytes), "video/mp4");
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var video = await db.Videos.SingleAsync(item => item.Id == videoId);
            video.OriginalFileKey = session.StorageKey;
            video.Status = VideoStatus.Processing;

            var job = await db.VideoProcessingJobs.SingleAsync(item => item.VideoId == videoId);
            job.Status = VideoProcessingStatus.Pending;
            job.Attempts = 0;
            job.StartedAt = null;
            job.LockedAt = null;
            job.CompletedAt = null;
            job.ErrorMessage = null;
            await db.SaveChangesAsync();
        }

        var thirdJob = await ClaimAndProcessNextAsync(factory);
        Assert.NotNull(thirdJob);
        Assert.Equal(3, processor.Calls);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var variants = await db.VideoVariants.Where(item => item.VideoId == videoId).ToListAsync();
            Assert.Equal(2, variants.Count);
            Assert.Equal(2, variants.Select(item => item.FileKey).Distinct().Count());

            var job = await db.VideoProcessingJobs.SingleAsync(item => item.VideoId == videoId);
            Assert.Equal(VideoProcessingStatus.Completed, job.Status);
            Assert.Equal(1, await db.VideoProcessingJobs.CountAsync(item => item.VideoId == videoId));

            var video = await db.Videos.SingleAsync(item => item.Id == videoId);
            Assert.Equal(VideoStatus.Ready, video.Status);
            Assert.Null(video.OriginalFileKey);
        }

        Assert.False(storage.Contains(session.StorageKey));
    }

    [Fact]
    public async Task Processing_Recovers_Stuck_Jobs_And_Respects_MaxAttempts()
    {
        await using var baseFactory = new AuthApiFactory();
        var storage = new InMemoryMediaStorage();
        await using var factory = WithStorageAndProcessor(baseFactory, storage, new FakeVideoProcessor());
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "processingrecover");
        var categoryId = await AddCategoryAsync(factory);
        var recoverable = await UploadAndCompleteAsync(factory, client, storage, owner.AccessToken, categoryId);
        var exhausted = await UploadAndCompleteAsync(factory, client, storage, owner.AccessToken, categoryId);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var recoverableJob = await db.VideoProcessingJobs.SingleAsync(item => item.VideoId == recoverable.VideoId);
            recoverableJob.Status = VideoProcessingStatus.Processing;
            recoverableJob.Attempts = 1;
            recoverableJob.StartedAt = DateTime.UtcNow.AddMinutes(-5);
            recoverableJob.LockedAt = DateTime.UtcNow.AddMinutes(-5);

            var exhaustedJob = await db.VideoProcessingJobs.SingleAsync(item => item.VideoId == exhausted.VideoId);
            exhaustedJob.Status = VideoProcessingStatus.Processing;
            exhaustedJob.Attempts = 3;
            exhaustedJob.StartedAt = DateTime.UtcNow.AddMinutes(-5);
            exhaustedJob.LockedAt = DateTime.UtcNow.AddMinutes(-5);
            await db.SaveChangesAsync();
        }

        using (var scope = factory.Services.CreateScope())
        {
            var helper = scope.ServiceProvider.GetRequiredService<VideoProcessingHelper>();
            var recovered = await helper.RecoverStuckJobsAsync(DateTime.UtcNow.AddMinutes(-1));
            Assert.Equal(2, recovered);
        }

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var recoverableJob = await db.VideoProcessingJobs.SingleAsync(item => item.VideoId == recoverable.VideoId);
            Assert.Equal(VideoProcessingStatus.Pending, recoverableJob.Status);
            Assert.Null(recoverableJob.StartedAt);
            Assert.Null(recoverableJob.LockedAt);
            var recoverableVideo = await db.Videos.SingleAsync(item => item.Id == recoverable.VideoId);
            Assert.Equal(VideoStatus.Processing, recoverableVideo.Status);

            var exhaustedJob = await db.VideoProcessingJobs.SingleAsync(item => item.VideoId == exhausted.VideoId);
            Assert.Equal(VideoProcessingStatus.Failed, exhaustedJob.Status);
            Assert.Null(exhaustedJob.LockedAt);
            Assert.NotNull(exhaustedJob.CompletedAt);
            Assert.NotNull(exhaustedJob.ErrorMessage);
            var exhaustedVideo = await db.Videos.SingleAsync(item => item.Id == exhausted.VideoId);
            Assert.Equal(VideoStatus.Failed, exhaustedVideo.Status);

            var helper = scope.ServiceProvider.GetRequiredService<VideoProcessingHelper>();
            var claimed = await helper.ClaimNextAsync();
            Assert.NotNull(claimed);
            Assert.Equal(recoverable.VideoId, claimed.VideoId);
        }
    }

    [Fact]
    public async Task Processing_Does_Not_Recover_Recently_Locked_Job()
    {
        await using var baseFactory = new AuthApiFactory();
        var storage = new InMemoryMediaStorage();
        await using var factory = WithStorageAndProcessor(baseFactory, storage, new FakeVideoProcessor());
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "processingrecent");
        var categoryId = await AddCategoryAsync(factory);
        var session = await UploadAndCompleteAsync(factory, client, storage, owner.AccessToken, categoryId);
        var lockedAt = DateTime.UtcNow.AddMinutes(-2);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var job = await db.VideoProcessingJobs.SingleAsync(item => item.VideoId == session.VideoId);
            job.Status = VideoProcessingStatus.Processing;
            job.Attempts = 1;
            job.StartedAt = lockedAt;
            job.LockedAt = lockedAt;
            await db.SaveChangesAsync();
        }

        using (var scope = factory.Services.CreateScope())
        {
            var helper = scope.ServiceProvider.GetRequiredService<VideoProcessingHelper>();
            // Таймаут зависания — 90 минут: свежий захват не должен сбрасываться при старте другого экземпляра.
            var recovered = await helper.RecoverStuckJobsAsync(DateTime.UtcNow.AddMinutes(-90));
            Assert.Equal(0, recovered);
        }

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var job = await db.VideoProcessingJobs.SingleAsync(item => item.VideoId == session.VideoId);
            Assert.Equal(VideoProcessingStatus.Processing, job.Status);
            Assert.Equal(lockedAt, job.LockedAt);
            Assert.Equal(1, job.Attempts);
        }
    }

    [Fact]
    public async Task Processing_Recovers_Processing_Job_Without_Lock_Timestamp()
    {
        await using var baseFactory = new AuthApiFactory();
        var storage = new InMemoryMediaStorage();
        await using var factory = WithStorageAndProcessor(baseFactory, storage, new FakeVideoProcessor());
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "processingnolock");
        var categoryId = await AddCategoryAsync(factory);
        var session = await UploadAndCompleteAsync(factory, client, storage, owner.AccessToken, categoryId);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var job = await db.VideoProcessingJobs.SingleAsync(item => item.VideoId == session.VideoId);
            job.Status = VideoProcessingStatus.Processing;
            job.Attempts = 1;
            job.StartedAt = DateTime.UtcNow.AddMinutes(-5);
            job.LockedAt = null;
            await db.SaveChangesAsync();
        }

        using (var scope = factory.Services.CreateScope())
        {
            var helper = scope.ServiceProvider.GetRequiredService<VideoProcessingHelper>();
            var recovered = await helper.RecoverStuckJobsAsync(DateTime.UtcNow.AddMinutes(-1));
            Assert.Equal(1, recovered);
        }

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var job = await db.VideoProcessingJobs.SingleAsync(item => item.VideoId == session.VideoId);
            Assert.Equal(VideoProcessingStatus.Pending, job.Status);
            Assert.Null(job.LockedAt);
        }
    }

    [Fact]
    public async Task Processing_Reclaim_Invalidates_Previous_Worker()
    {
        await using var baseFactory = new AuthApiFactory();
        var storage = new InMemoryMediaStorage();
        await using var factory = WithStorageAndProcessor(baseFactory, storage, new FakeVideoProcessor());
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "processingreclaim");
        var categoryId = await AddCategoryAsync(factory);
        var session = await UploadAndCompleteAsync(factory, client, storage, owner.AccessToken, categoryId);

        using var firstScope = factory.Services.CreateScope();
        var firstHelper = firstScope.ServiceProvider.GetRequiredService<VideoProcessingHelper>();
        var firstClaim = await firstHelper.ClaimNextAsync();
        Assert.NotNull(firstClaim);

        // Имитируем долгую обработку: захват первого воркера протух, задание перехватил второй.
        var staleLock = DateTime.UtcNow.AddMinutes(-120);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var job = await db.VideoProcessingJobs.SingleAsync(item => item.VideoId == session.VideoId);
            job.LockedAt = staleLock;
            await db.SaveChangesAsync();
        }

        using (var secondScope = factory.Services.CreateScope())
        {
            var secondHelper = secondScope.ServiceProvider.GetRequiredService<VideoProcessingHelper>();
            var recovered = await secondHelper.RecoverStuckJobsAsync(DateTime.UtcNow.AddMinutes(-90));
            Assert.Equal(1, recovered);

            var secondClaim = await secondHelper.ClaimNextAsync();
            Assert.NotNull(secondClaim);
            Assert.Equal(firstClaim.VideoId, secondClaim.VideoId);
            Assert.Equal(2, secondClaim.Attempts);
            Assert.NotNull(secondClaim.LockedAt);
        }

        // Первый воркер пытается завершить задание, но владение уже потеряно.
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var job = await db.VideoProcessingJobs.SingleAsync(item => item.VideoId == session.VideoId);
            Assert.Equal(2, job.Attempts);
            Assert.NotNull(job.LockedAt);
        }

        var firstDb = firstScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        firstClaim.Status = VideoProcessingStatus.Completed;
        firstClaim.CompletedAt = DateTime.UtcNow;
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => firstDb.SaveChangesAsync());
    }

    [Fact]
    public async Task Processing_Does_Not_Create_Hls_For_Deleted_Video()
    {
        await using var baseFactory = new AuthApiFactory();
        var storage = new InMemoryMediaStorage();
        var processor = new FakeVideoProcessor();
        await using var factory = WithStorageAndProcessor(baseFactory, storage, processor);
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "processingdeleted");
        var categoryId = await AddCategoryAsync(factory);
        var session = await UploadAndCompleteAsync(factory, client, storage, owner.AccessToken, categoryId);
        await storage.SaveAsync(session.StorageKey, new MemoryStream(new byte[] { 1, 2, 3 }), "video/mp4");

        using var processingScope = factory.Services.CreateScope();
        var helper = processingScope.ServiceProvider.GetRequiredService<VideoProcessingHelper>();
        var job = await helper.ClaimNextAsync();
        Assert.NotNull(job);

        using (var deleteScope = factory.Services.CreateScope())
        {
            var db = deleteScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var video = await db.Videos.SingleAsync(item => item.Id == session.VideoId);
            db.Videos.Remove(video);
            await db.SaveChangesAsync();
        }

        await helper.ProcessJobAsync(job);

        Assert.Equal(0, processor.Calls);
        Assert.DoesNotContain(storage.Objects.Keys, key => key.Contains("/hls/", StringComparison.Ordinal));
        Assert.DoesNotContain(storage.Objects.Keys, key => key.Contains("/thumbnails/", StringComparison.Ordinal));
    }

    [Fact]
    public async Task FFmpeg_Processor_Reports_Missing_Binary()
    {
        var workDirectory = Path.Combine(Path.GetTempPath(), $"veyra-ffmpeg-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(workDirectory);
        try
        {
            var inputPath = Path.Combine(workDirectory, "source");
            await File.WriteAllBytesAsync(inputPath, new byte[] { 1, 2, 3 });

            var settings = new VideoProcessingSettings
            {
                FFmpegPath = "veyra-missing-ffmpeg",
                FFprobePath = "veyra-missing-ffprobe"
            };
            var processor = new FFmpegVideoProcessor(
                Options.Create(settings),
                NullLogger<FFmpegVideoProcessor>.Instance);

            var exception = await Assert.ThrowsAsync<VideoProcessingException>(() =>
                processor.ProcessAsync(inputPath, Path.Combine(workDirectory, "output")));
            Assert.Contains("veyra-missing-ffprobe", exception.Message);
        }
        finally
        {
            if (Directory.Exists(workDirectory))
            {
                Directory.Delete(workDirectory, recursive: true);
            }
        }
    }

    [Theory]
    [InlineData("{\"streams\":[{\"width\":1920,\"height\":1080,\"side_data_list\":[{\"rotation\":-90}]}],\"format\":{\"duration\":\"12.5\"}}", 1080, 1920, 13)]
    [InlineData("{\"streams\":[{\"width\":1920,\"height\":1080,\"side_data_list\":[{\"rotation\":90}]}],\"format\":{\"duration\":\"12.4\"}}", 1080, 1920, 12)]
    [InlineData("{\"streams\":[{\"width\":1920,\"height\":1080,\"tags\":{\"rotate\":\"270\"}}],\"format\":{\"duration\":\"10\"}}", 1080, 1920, 10)]
    [InlineData("{\"streams\":[{\"width\":1920,\"height\":1080,\"tags\":{\"rotate\":\"180\"}}],\"format\":{\"duration\":\"10\"}}", 1920, 1080, 10)]
    [InlineData("{\"streams\":[{\"width\":1080,\"height\":1920,\"duration\":\"9.6\"}],\"format\":{\"duration\":\"9.6\"}}", 1080, 1920, 10)]
    public void FFmpeg_Probe_Applies_Rotation_To_Display_Dimensions(
        string json,
        int expectedWidth,
        int expectedHeight,
        int expectedDurationSeconds)
    {
        var probe = FFmpegVideoProcessor.ParseProbeOutput(json);

        Assert.Equal(expectedWidth, probe.Width);
        Assert.Equal(expectedHeight, probe.Height);
        Assert.Equal(expectedDurationSeconds, probe.DurationSeconds);
    }

    [Fact]
    public void FFmpeg_Probe_Rejects_Invalid_Json_And_Missing_Resolution()
    {
        Assert.Throws<VideoProcessingException>(() => FFmpegVideoProcessor.ParseProbeOutput("not-json"));
        Assert.Throws<VideoProcessingException>(() =>
            FFmpegVideoProcessor.ParseProbeOutput("{\"streams\":[{\"width\":0,\"height\":0}]}"));
    }

    [Fact]
    public async Task FFmpeg_Processor_Kills_Running_Process_On_Cancellation()
    {
        var workDirectory = Path.Combine(Path.GetTempPath(), $"veyra-ffmpeg-cancel-{Guid.NewGuid():N}");
        Directory.CreateDirectory(workDirectory);
        try
        {
            var markerPath = Path.Combine(workDirectory, "marker.txt");
            var processor = new FFmpegVideoProcessor(
                Options.Create(new VideoProcessingSettings()),
                NullLogger<FFmpegVideoProcessor>.Instance);

            string executable;
            string[] arguments;
            if (OperatingSystem.IsWindows())
            {
                executable = "cmd.exe";
                arguments = new[]
                {
                    "/c",
                    $"ping -n 3 127.0.0.1 > nul & echo done> \"{markerPath}\""
                };
            }
            else
            {
                executable = "/bin/sh";
                arguments = new[]
                {
                    "-c",
                    $"sleep 2 && echo done > \"{markerPath}\""
                };
            }

            using var cts = new CancellationTokenSource();
            var runTask = processor.RunProcessAsync(executable, arguments, cts.Token);

            await Task.Delay(300);
            cts.Cancel();

            var started = DateTime.UtcNow;
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => runTask);
            Assert.True(DateTime.UtcNow - started < TimeSpan.FromSeconds(10));

            await Task.Delay(3000);
            Assert.False(File.Exists(markerPath));
        }
        finally
        {
            if (Directory.Exists(workDirectory))
            {
                Directory.Delete(workDirectory, recursive: true);
            }
        }
    }

    [Fact]
    public async Task Update_Cannot_Publish_Video_Before_Processing_Completes()
    {
        await using var baseFactory = new AuthApiFactory();
        var storage = new InMemoryMediaStorage();
        await using var factory = WithStorage(baseFactory, storage);
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "publishdraft");
        var categoryId = await AddCategoryAsync(factory);
        var session = await CreateUploadSessionAsync(factory, client, owner.AccessToken, categoryId, FileSizeTwoParts);
        var editPath = $"/api/videos/my/{session.VideoId}";

        using var publishDraft = await SendJsonAsync(client, HttpMethod.Put, editPath, owner.AccessToken, new
        {
            title = "Draft",
            description = "",
            categoryId,
            visibility = "Public"
        });
        Assert.Equal(HttpStatusCode.Conflict, publishDraft.StatusCode);

        using var editTitle = await SendJsonAsync(client, HttpMethod.Put, editPath, owner.AccessToken, new
        {
            title = "Draft renamed",
            description = "",
            categoryId
        });
        Assert.Equal(HttpStatusCode.OK, editTitle.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var video = await db.Videos.SingleAsync(item => item.Id == session.VideoId);
            Assert.Equal(VideoVisibility.Private, video.Visibility);
            video.Status = VideoStatus.Ready;
            await db.SaveChangesAsync();
        }

        using var publishReady = await SendJsonAsync(client, HttpMethod.Put, editPath, owner.AccessToken, new
        {
            title = "Draft renamed",
            description = "",
            categoryId,
            visibility = "Public"
        });
        Assert.Equal(HttpStatusCode.OK, publishReady.StatusCode);
    }

    [Fact]
    public async Task Playback_Session_Rewrites_Playlists_And_Signs_Segments()
    {
        await using var baseFactory = new AuthApiFactory();
        var storage = new InMemoryMediaStorage();
        await using var factory = WithStorageAndProcessor(
            baseFactory,
            storage,
            new FakeVideoProcessor(),
            configurePlayback: settings =>
            {
                settings.SessionLifetimeMinutes = 10;
                settings.SegmentUrlLifetimeMinutes = 5;
            });
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "playbackowner");
        var categoryId = await AddCategoryAsync(factory);
        var videoId = await SeedPlaybackVideoAsync(factory, storage, owner.UserId, categoryId, VideoVisibility.Public);

        using var created = await client.PostAsync($"/api/videos/{videoId}/playback-sessions", null);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var body = await created.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        var sessionId = body.GetProperty("sessionId").GetGuid();
        Assert.Equal(videoId, body.GetProperty("videoId").GetGuid());
        var masterUrl = body.GetProperty("masterPlaylistUrl").GetString();
        Assert.Equal($"/api/videos/{videoId}/playback/{sessionId}/master.m3u8", masterUrl);
        var expiresAt = body.GetProperty("expiresAt").GetDateTime();
        Assert.InRange(expiresAt, DateTime.UtcNow.AddMinutes(9), DateTime.UtcNow.AddMinutes(11));

        using var masterResponse = await client.GetAsync(masterUrl);
        Assert.Equal(HttpStatusCode.OK, masterResponse.StatusCode);
        Assert.Equal("application/vnd.apple.mpegurl", masterResponse.Content.Headers.ContentType?.MediaType);
        Assert.True(masterResponse.Headers.CacheControl?.NoStore);
        var masterText = await masterResponse.Content.ReadAsStringAsync();
        Assert.Contains("#EXTM3U", masterText);
        Assert.Contains("720p/playlist.m3u8", masterText);
        Assert.Contains("480p/playlist.m3u8", masterText);
        Assert.DoesNotContain("storage.test", masterText);
        Assert.DoesNotContain($"/hls/", masterText);

        var variantUrl = $"/api/videos/{videoId}/playback/{sessionId}/720p/playlist.m3u8";
        using var variantResponse = await client.GetAsync(variantUrl);
        Assert.Equal(HttpStatusCode.OK, variantResponse.StatusCode);
        Assert.Equal("application/vnd.apple.mpegurl", variantResponse.Content.Headers.ContentType?.MediaType);
        Assert.True(variantResponse.Headers.CacheControl?.NoStore);
        var variantText = await variantResponse.Content.ReadAsStringAsync();
        Assert.DoesNotContain("\nsegment_000.ts", variantText);

        var segmentLines = variantText
            .Split('\n')
            .Select(line => line.Trim())
            .Where(line => line.Length > 0 && !line.StartsWith('#'))
            .ToList();
        Assert.Equal(2, segmentLines.Count);
        Assert.All(segmentLines, line =>
            Assert.StartsWith($"https://storage.test/videos/{videoId}/hls/720p/segment_", line));
        Assert.Contains(segmentLines, line => line.Contains("segment_000.ts"));
        Assert.Contains(segmentLines, line => line.Contains("segment_001.ts"));
        Assert.Equal(2, storage.ReadUrlRequests.Count);
        Assert.All(storage.ReadUrlRequests, request =>
        {
            Assert.StartsWith($"videos/{videoId}/hls/720p/segment_", request.Key);
            Assert.InRange(request.ExpiresIn, TimeSpan.FromMinutes(4), TimeSpan.FromMinutes(5));
        });

        // Неизвестный вариант и попытки path traversal отклоняются.
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(
            $"/api/videos/{videoId}/playback/{sessionId}/1080p/playlist.m3u8")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(
            $"/api/videos/{videoId}/playback/{sessionId}/%2e%2e/playlist.m3u8")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(
            $"/api/videos/{videoId}/playback/{sessionId}/..%2F..%2Fsource/playlist.m3u8")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(
            $"/api/videos/{videoId}/playback/{Guid.NewGuid()}/master.m3u8")).StatusCode);

        // Сессия нельзя использовать для другого видео.
        var otherVideoId = await SeedPlaybackVideoAsync(factory, storage, owner.UserId, categoryId, VideoVisibility.Public);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(
            $"/api/videos/{otherVideoId}/playback/{sessionId}/master.m3u8")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(
            $"/api/videos/{otherVideoId}/playback/{sessionId}/720p/playlist.m3u8")).StatusCode);
    }

    [Fact]
    public async Task Playback_Enforces_Visibility_Status_And_Owner()
    {
        await using var baseFactory = new AuthApiFactory();
        var storage = new InMemoryMediaStorage();
        await using var factory = WithStorage(baseFactory, storage);
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "playbackaccessowner");
        var stranger = await RegisterAsync(client, "playbackaccessstranger");
        var categoryId = await AddCategoryAsync(factory);

        var publicReady = await SeedPlaybackVideoAsync(factory, storage, owner.UserId, categoryId, VideoVisibility.Public);
        var unlistedReady = await SeedPlaybackVideoAsync(factory, storage, owner.UserId, categoryId, VideoVisibility.Unlisted);
        var privateReady = await SeedPlaybackVideoAsync(factory, storage, owner.UserId, categoryId, VideoVisibility.Private);
        var publicProcessing = await SeedPlaybackVideoAsync(factory, storage, owner.UserId, categoryId, VideoVisibility.Public, VideoStatus.Processing);
        var failed = await SeedPlaybackVideoAsync(factory, storage, owner.UserId, categoryId, VideoVisibility.Public, VideoStatus.Failed);
        var privateProcessing = await SeedPlaybackVideoAsync(factory, storage, owner.UserId, categoryId, VideoVisibility.Private, VideoStatus.Processing);

        Assert.Equal(HttpStatusCode.Created, (await CreatePlaybackSessionAsync(client, publicReady)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await CreatePlaybackSessionAsync(client, unlistedReady)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await CreatePlaybackSessionAsync(client, privateReady)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await CreatePlaybackSessionAsync(client, privateReady, stranger.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await CreatePlaybackSessionAsync(client, privateReady, owner.AccessToken)).StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await CreatePlaybackSessionAsync(client, publicProcessing)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await CreatePlaybackSessionAsync(client, publicProcessing, owner.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await CreatePlaybackSessionAsync(client, failed)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await CreatePlaybackSessionAsync(client, failed, owner.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await CreatePlaybackSessionAsync(client, privateProcessing, owner.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await CreatePlaybackSessionAsync(client, Guid.NewGuid())).StatusCode);

        foreach (var id in new[] { publicProcessing, failed, privateProcessing })
        {
            using var studioVideo = await SendAuthorizedAsync(
                client, HttpMethod.Get, $"/api/videos/my/{id}", owner.AccessToken);
            Assert.Equal(HttpStatusCode.OK, studioVideo.StatusCode);
            var metadata = await studioVideo.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
            Assert.False(metadata.GetProperty("isReadyForPlayback").GetBoolean());
        }
    }

    [Theory]
    [InlineData(VideoVisibility.Public)]
    [InlineData(VideoVisibility.Unlisted)]
    [InlineData(VideoVisibility.Private)]
    public async Task Owner_Can_Watch_Ready_Studio_Video(VideoVisibility visibility)
    {
        await using var baseFactory = new AuthApiFactory();
        var storage = new InMemoryMediaStorage();
        await using var factory = WithStorage(baseFactory, storage);
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "studioplaybackowner");
        var stranger = await RegisterAsync(client, "studioplaybackstranger");
        var categoryId = await AddCategoryAsync(factory);
        var videoId = await SeedPlaybackVideoAsync(factory, storage, owner.UserId, categoryId, visibility);
        var otherVideoId = await SeedPlaybackVideoAsync(
            factory, storage, stranger.UserId, categoryId, VideoVisibility.Private);

        foreach (var path in new[] { $"/api/videos/my/{videoId}", $"/api/videos/{videoId}" })
        {
            using var metadata = await SendAuthorizedAsync(client, HttpMethod.Get, path, owner.AccessToken);
            Assert.Equal(HttpStatusCode.OK, metadata.StatusCode);
            var video = await metadata.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
            Assert.True(video.GetProperty("isReadyForPlayback").GetBoolean());
        }

        using var created = await CreatePlaybackSessionAsync(client, videoId, owner.AccessToken);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var session = await created.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        var masterUrl = session.GetProperty("masterPlaylistUrl").GetString()!;
        var variantUrl = masterUrl.Replace("master.m3u8", "720p/playlist.m3u8");
        using var master = await client.GetAsync(masterUrl);
        using var variant = await client.GetAsync(variantUrl);
        Assert.Equal(HttpStatusCode.OK, master.StatusCode);
        Assert.Contains("720p/playlist.m3u8", await master.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, variant.StatusCode);
        Assert.NotEmpty(storage.ReadUrlRequests);

        using var otherMetadata = await SendAuthorizedAsync(
            client, HttpMethod.Get, $"/api/videos/{otherVideoId}", owner.AccessToken);
        Assert.Equal(HttpStatusCode.NotFound, otherMetadata.StatusCode);
        using var otherSession = await CreatePlaybackSessionAsync(client, otherVideoId, owner.AccessToken);
        Assert.Equal(HttpStatusCode.NotFound, otherSession.StatusCode);

        var signedCount = storage.ReadUrlRequests.Count;
        foreach (var url in new[] { masterUrl, variantUrl })
        {
            using var substituted = await client.GetAsync(url.Replace(videoId.ToString(), otherVideoId.ToString()));
            Assert.Equal(HttpStatusCode.NotFound, substituted.StatusCode);
        }
        Assert.Equal(signedCount, storage.ReadUrlRequests.Count);
    }

    [Fact]
    public async Task Playback_Revokes_Expired_Session_And_Changed_Access()
    {
        await using var baseFactory = new AuthApiFactory();
        var storage = new InMemoryMediaStorage();
        await using var factory = WithStorage(baseFactory, storage);
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "playbackrevoke");
        var categoryId = await AddCategoryAsync(factory);
        var videoId = await SeedPlaybackVideoAsync(factory, storage, owner.UserId, categoryId, VideoVisibility.Public);

        using var created = await CreatePlaybackSessionAsync(client, videoId);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var sessionId = (await created.Content.ReadFromJsonAsync<JsonElement>(JsonOptions))
            .GetProperty("sessionId").GetGuid();
        var masterUrl = $"/api/videos/{videoId}/playback/{sessionId}/master.m3u8";

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(masterUrl)).StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var video = await db.Videos.SingleAsync(item => item.Id == videoId);
            video.Visibility = VideoVisibility.Private;
            await db.SaveChangesAsync();
        }

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(masterUrl)).StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var video = await db.Videos.SingleAsync(item => item.Id == videoId);
            video.Visibility = VideoVisibility.Public;
            await db.SaveChangesAsync();
        }

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(masterUrl)).StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var session = await db.VideoPlaybackSessions.SingleAsync(item => item.Id == sessionId);
            session.ExpiresAt = DateTime.UtcNow.AddMinutes(-1);
            await db.SaveChangesAsync();
        }

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(masterUrl)).StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var session = await db.VideoPlaybackSessions.SingleAsync(item => item.Id == sessionId);
            session.ExpiresAt = DateTime.UtcNow.AddHours(1);
            await db.SaveChangesAsync();

            var video = await db.Videos.SingleAsync(item => item.Id == videoId);
            db.Videos.Remove(video);
            await db.SaveChangesAsync();
        }

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(masterUrl)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(
            $"/api/videos/{videoId}/playback/{sessionId}/720p/playlist.m3u8")).StatusCode);
    }

    [Fact]
    public async Task Playback_Rejects_Unsafe_Playlist_References_And_Storage_Errors()
    {
        await using var baseFactory = new AuthApiFactory();
        var storage = new InMemoryMediaStorage();
        await using var factory = WithStorage(baseFactory, storage);
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "playbacksafety");
        var categoryId = await AddCategoryAsync(factory);
        var videoId = await SeedPlaybackVideoAsync(factory, storage, owner.UserId, categoryId, VideoVisibility.Public);

        using var created = await CreatePlaybackSessionAsync(client, videoId);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var sessionId = (await created.Content.ReadFromJsonAsync<JsonElement>(JsonOptions))
            .GetProperty("sessionId").GetGuid();
        var masterUrl = $"/api/videos/{videoId}/playback/{sessionId}/master.m3u8";
        var variantUrl = $"/api/videos/{videoId}/playback/{sessionId}/720p/playlist.m3u8";

        await storage.SaveAsync(
            VideoStorageKeys.MasterPlaylist(videoId),
            new MemoryStream(Encoding.UTF8.GetBytes(
                "#EXTM3U\n#EXT-X-STREAM-INF:BANDWIDTH=1\n../evil/playlist.m3u8\n")),
            "application/vnd.apple.mpegurl");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.GetAsync(masterUrl)).StatusCode);

        await storage.SaveAsync(
            VideoStorageKeys.MasterPlaylist(videoId),
            new MemoryStream(Encoding.UTF8.GetBytes(ValidMasterPlaylist)),
            "application/vnd.apple.mpegurl");
        await storage.SaveAsync(
            VideoStorageKeys.VariantPlaylist(videoId, "720p"),
            new MemoryStream(Encoding.UTF8.GetBytes(
                "#EXTM3U\n#EXTINF:6.0,\n../source/original\n#EXT-X-ENDLIST\n")),
            "application/vnd.apple.mpegurl");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.GetAsync(variantUrl)).StatusCode);
        Assert.Empty(storage.ReadUrlRequests);

        await storage.SaveAsync(
            VideoStorageKeys.VariantPlaylist(videoId, "720p"),
            new MemoryStream(Encoding.UTF8.GetBytes(ValidVariantPlaylist)),
            "application/vnd.apple.mpegurl");

        storage.SupportsReadUrls = false;
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.GetAsync(variantUrl)).StatusCode);
        storage.SupportsReadUrls = true;

        storage.ReadUrlError = new MediaStorageException("S3 is unavailable");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.GetAsync(variantUrl)).StatusCode);
        storage.ReadUrlError = null;

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(variantUrl)).StatusCode);
    }

    [Fact]
    public async Task Playback_Returns_NotFound_When_Master_Is_Missing()
    {
        await using var baseFactory = new AuthApiFactory();
        var storage = new InMemoryMediaStorage();
        await using var factory = WithStorage(baseFactory, storage);
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "playbackmissing");
        var categoryId = await AddCategoryAsync(factory);
        var videoId = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId, visibility: VideoVisibility.Public);

        using var created = await CreatePlaybackSessionAsync(client, videoId);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var sessionId = (await created.Content.ReadFromJsonAsync<JsonElement>(JsonOptions))
            .GetProperty("sessionId").GetGuid();

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(
            $"/api/videos/{videoId}/playback/{sessionId}/master.m3u8")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(
            $"/api/videos/{videoId}/playback/{sessionId}/720p/playlist.m3u8")).StatusCode);
    }

    private static WebApplicationFactory<Program> WithStorageAndProcessor(
        AuthApiFactory baseFactory,
        IMediaStorage storage,
        IVideoProcessor processor,
        Action<VideoProcessingSettings>? configureProcessing = null,
        Action<PlaybackSettings>? configurePlayback = null)
    {
        return baseFactory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IMediaStorage>();
                services.AddSingleton(storage);
                services.RemoveAll<IVideoProcessor>();
                services.AddSingleton(processor);

                if (configureProcessing != null)
                {
                    services.Configure<VideoProcessingSettings>(configureProcessing);
                }

                if (configurePlayback != null)
                {
                    services.Configure<PlaybackSettings>(configurePlayback);
                }
            });
        });
    }

    private static async Task<CreatedSession> UploadAndCompleteAsync(
        WebApplicationFactory<Program> factory,
        HttpClient client,
        InMemoryMediaStorage storage,
        string accessToken,
        Guid categoryId)
    {
        var session = await CreateUploadSessionAsync(factory, client, accessToken, categoryId, FileSizeTwoParts);
        storage.AddPart(session.StorageUploadId, 1, PartSize);
        storage.AddPart(session.StorageUploadId, 2, 1000);

        var complete = await SendAuthorizedAsync(
            client,
            HttpMethod.Post,
            $"/api/videos/uploads/{session.Id}/complete",
            accessToken);
        Assert.Equal(HttpStatusCode.OK, complete.StatusCode);
        return session;
    }

    private static async Task<VideoProcessingJob?> ClaimAndProcessNextAsync(
        WebApplicationFactory<Program> factory)
    {
        using var scope = factory.Services.CreateScope();
        var helper = scope.ServiceProvider.GetRequiredService<VideoProcessingHelper>();
        var job = await helper.ClaimNextAsync();
        if (job != null)
        {
            await helper.ProcessJobAsync(job);
        }

        return job;
    }

    private static async Task<Guid> SeedPlaybackVideoAsync(
        WebApplicationFactory<Program> factory,
        InMemoryMediaStorage storage,
        Guid authorId,
        Guid categoryId,
        VideoVisibility visibility,
        VideoStatus status = VideoStatus.Ready)
    {
        var videoId = await TestVideoSeeder.SeedVideoAsync(
            factory,
            authorId,
            categoryId,
            status: status,
            visibility: visibility);

        var hlsRoot = VideoStorageKeys.HlsRoot(videoId);
        await storage.SaveAsync(
            VideoStorageKeys.MasterPlaylist(videoId),
            new MemoryStream(Encoding.UTF8.GetBytes(ValidMasterPlaylist)),
            "application/vnd.apple.mpegurl");

        foreach (var (quality, width, height, bitrate) in new[]
                 {
                     ("720p", 1280, 720, 2800),
                     ("480p", 854, 480, 1200)
                 })
        {
            await storage.SaveAsync(
                VideoStorageKeys.VariantPlaylist(videoId, quality),
                new MemoryStream(Encoding.UTF8.GetBytes(ValidVariantPlaylist)),
                "application/vnd.apple.mpegurl");
            await storage.SaveAsync(
                $"{VideoStorageKeys.VariantDirectory(videoId, quality)}/segment_000.ts",
                new MemoryStream(new byte[] { 1, 2, 3 }),
                "video/mp2t");
            await storage.SaveAsync(
                $"{VideoStorageKeys.VariantDirectory(videoId, quality)}/segment_001.ts",
                new MemoryStream(new byte[] { 4, 5, 6 }),
                "video/mp2t");

            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.VideoVariants.Add(new VideoVariant
            {
                VideoId = videoId,
                Format = VideoVariantFormat.Hls,
                Width = width,
                Height = height,
                BitrateKbps = bitrate,
                Codec = "h264",
                FileKey = $"{hlsRoot}/{quality}/playlist.m3u8",
                FileSizeBytes = 128
            });
            await db.SaveChangesAsync();
        }

        return videoId;
    }

    private static async Task<HttpResponseMessage> CreatePlaybackSessionAsync(
        HttpClient client,
        Guid videoId,
        string? accessToken = null)
    {
        var url = $"/api/videos/{videoId}/playback-sessions";
        if (accessToken == null)
        {
            return await client.PostAsync(url, null);
        }

        return await SendAuthorizedAsync(client, HttpMethod.Post, url, accessToken);
    }

    private sealed class FakeVideoProcessor : IVideoProcessor
    {
        public int Calls { get; private set; }
        public int DurationSeconds { get; set; } = 12;
        public int FailuresRemaining { get; set; }
        public Exception? ExceptionToThrow { get; set; }
        public List<string> InputPaths { get; } = new();
        public List<byte[]> InputContents { get; } = new();

        public async Task<VideoProcessingResult> ProcessAsync(
            string inputPath,
            string outputDirectory,
            CancellationToken cancellationToken = default)
        {
            Calls++;
            InputPaths.Add(inputPath);
            InputContents.Add(await File.ReadAllBytesAsync(inputPath, cancellationToken));

            if (FailuresRemaining > 0)
            {
                FailuresRemaining--;
                throw ExceptionToThrow ?? new VideoProcessingException("FFmpeg завершился с ошибкой.");
            }

            return WriteDefaultResult(outputDirectory, durationSeconds: DurationSeconds);
        }

        private static VideoProcessingResult WriteDefaultResult(
            string outputDirectory,
            int width = 1280,
            int height = 720,
            int durationSeconds = 12)
        {
            var files = new List<string>();
            var variants = new List<VideoVariantResult>();
            var hlsRoot = Path.Combine(outputDirectory, "hls");
            Directory.CreateDirectory(hlsRoot);

            foreach (var plan in VideoTranscodingPlan.Create(width, height))
            {
                var directory = Path.Combine(hlsRoot, plan.Name);
                Directory.CreateDirectory(directory);
                File.WriteAllText(
                    Path.Combine(directory, "playlist.m3u8"),
                    ValidVariantPlaylist,
                    new UTF8Encoding(false));
                File.WriteAllBytes(Path.Combine(directory, "segment_000.ts"), new byte[] { 1, 2, 3, 4 });
                File.WriteAllBytes(Path.Combine(directory, "segment_001.ts"), new byte[] { 5, 6, 7, 8 });

                var playlistRelative = $"hls/{plan.Name}/playlist.m3u8";
                var variantFiles = new List<string>
                {
                    playlistRelative,
                    $"hls/{plan.Name}/segment_000.ts",
                    $"hls/{plan.Name}/segment_001.ts"
                };
                variants.Add(new VideoVariantResult(
                    plan.Name,
                    plan.Width,
                    plan.Height,
                    plan.BitrateKbps,
                    playlistRelative,
                    variantFiles,
                    128));
                files.AddRange(variantFiles);
            }

            var master = new StringBuilder();
            master.Append("#EXTM3U\n#EXT-X-VERSION:3\n");
            foreach (var variant in variants)
            {
                var bandwidth = (variant.BitrateKbps + VideoTranscodingPlan.AudioBitrateKbps) * 1000;
                master.Append($"#EXT-X-STREAM-INF:BANDWIDTH={bandwidth},RESOLUTION={variant.Width}x{variant.Height}\n");
                master.Append($"{variant.Name}/playlist.m3u8\n");
            }

            File.WriteAllText(
                Path.Combine(hlsRoot, "master.m3u8"),
                master.ToString(),
                new UTF8Encoding(false));
            files.Add("hls/master.m3u8");

            Directory.CreateDirectory(Path.Combine(outputDirectory, "thumbnails"));
            File.WriteAllBytes(
                Path.Combine(outputDirectory, "thumbnails", "first-frame.jpg"),
                new byte[] { 0xFF, 0xD8, 0xFF, 0xD9 });
            files.Add("thumbnails/first-frame.jpg");

            return new VideoProcessingResult(
                new VideoProbeResult(width, height, durationSeconds),
                "thumbnails/first-frame.jpg",
                variants,
                files);
        }
    }
}
