using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Backend.Application.Common;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Backend.Tests;

public partial class VideoUploadFlowTests
{
    [Fact]
    public async Task Upload_Create_WithoutContentType_DefaultsToVideo()
    {
        await using var factory = new AuthApiFactory();
        using var client = CreateClient(factory);
        var owner = await RegisterAsync(client, "shortdefault");
        var categoryId = await AddCategoryAsync(factory);

        var response = await SendJsonAsync(client, HttpMethod.Post, "/api/videos/uploads", owner.AccessToken, new
        {
            categoryId,
            fileName = "movie.mp4",
            mimeType = "video/mp4",
            fileSize = FileSizeTwoParts
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        var videoId = body.GetProperty("videoId").GetGuid();
        var sessionId = body.GetProperty("id").GetGuid();

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var video = await db.Videos.SingleAsync(item => item.Id == videoId);
        var session = await db.VideoUploadSessions.AsNoTracking().SingleAsync(item => item.Id == sessionId);
        Assert.Equal(VideoContentType.Video, video.ContentType);
        Assert.Equal("video/mp4", session.ContentType);
    }

    [Fact]
    public async Task Upload_Create_WithShortContentType_SavesShort()
    {
        await using var factory = new AuthApiFactory();
        using var client = CreateClient(factory);
        var owner = await RegisterAsync(client, "shorttype");
        var categoryId = await AddCategoryAsync(factory);

        var session = await CreateUploadSessionWithTypeAsync(factory, client, owner.AccessToken, categoryId, "Short", "video/mp4");

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var video = await db.Videos.SingleAsync(item => item.Id == session.VideoId);
        var storedSession = await db.VideoUploadSessions.AsNoTracking().SingleAsync(item => item.Id == session.Id);
        Assert.Equal(VideoContentType.Short, video.ContentType);
        Assert.Equal("video/mp4", storedSession.ContentType);
    }

    [Fact]
    public async Task Upload_Create_WithVideoContentType_SavesVideo()
    {
        await using var factory = new AuthApiFactory();
        using var client = CreateClient(factory);
        var owner = await RegisterAsync(client, "videotype");
        var categoryId = await AddCategoryAsync(factory);

        var session = await CreateUploadSessionWithTypeAsync(factory, client, owner.AccessToken, categoryId, "Video", "video/mp4");

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var video = await db.Videos.SingleAsync(item => item.Id == session.VideoId);
        Assert.Equal(VideoContentType.Video, video.ContentType);
    }

    [Fact]
    public async Task Upload_Create_WithLegacyMimeContentType_StillCreatesVideo()
    {
        await using var factory = new AuthApiFactory();
        using var client = CreateClient(factory);
        var owner = await RegisterAsync(client, "legacymime");
        var categoryId = await AddCategoryAsync(factory);

        var session = await CreateUploadSessionWithTypeAsync(factory, client, owner.AccessToken, categoryId, "video/mp4", null);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var video = await db.Videos.SingleAsync(item => item.Id == session.VideoId);
        var storedSession = await db.VideoUploadSessions.AsNoTracking().SingleAsync(item => item.Id == session.Id);
        Assert.Equal(VideoContentType.Video, video.ContentType);
        Assert.Equal("video/mp4", storedSession.ContentType);
    }

    [Fact]
    public async Task Upload_Create_WithUnknownContentType_IsRejected()
    {
        await using var factory = new AuthApiFactory();
        using var client = CreateClient(factory);
        var owner = await RegisterAsync(client, "badtype");
        var categoryId = await AddCategoryAsync(factory);

        var response = await SendJsonAsync(client, HttpMethod.Post, "/api/videos/uploads", owner.AccessToken, new
        {
            categoryId,
            fileName = "movie.mp4",
            contentType = "Audio",
            mimeType = "video/mp4",
            fileSize = FileSizeTwoParts
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Недопустимый тип контента", body);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Equal(0, await db.VideoUploadSessions.CountAsync());
        Assert.Equal(0, await db.Videos.CountAsync());
    }

    [Fact]
    public async Task Processing_ShortAt180Seconds_BecomesReady()
    {
        await using var baseFactory = new AuthApiFactory();
        var storage = new InMemoryMediaStorage();
        var processor = new FakeVideoProcessor { DurationSeconds = 180 };
        await using var factory = WithStorageAndProcessor(baseFactory, storage, processor);
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "short180");
        var categoryId = await AddCategoryAsync(factory);
        var session = await UploadAndCompleteWithTypeAsync(factory, client, storage, owner.AccessToken, categoryId, "Short");

        var job = await ClaimAndProcessNextAsync(factory);

        Assert.NotNull(job);
        Assert.Equal(VideoProcessingStatus.Completed, job.Status);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var video = await db.Videos.SingleAsync(item => item.Id == session.VideoId);
        Assert.Equal(VideoStatus.Ready, video.Status);
        Assert.Equal(VideoContentType.Short, video.ContentType);
        Assert.Equal(180, video.DurationSeconds);
        Assert.True(storage.Contains(VideoStorageKeys.MasterPlaylist(session.VideoId)));
    }

    [Fact]
    public async Task Processing_ShortOver180Seconds_FailsAndKeepsOriginal()
    {
        await using var baseFactory = new AuthApiFactory();
        var storage = new InMemoryMediaStorage();
        var processor = new FakeVideoProcessor { DurationSeconds = 181 };
        await using var factory = WithStorageAndProcessor(baseFactory, storage, processor);
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "short181");
        var categoryId = await AddCategoryAsync(factory);
        var session = await UploadAndCompleteWithTypeAsync(factory, client, storage, owner.AccessToken, categoryId, "Short");

        var job = await ClaimAndProcessNextAsync(factory);

        Assert.NotNull(job);
        Assert.Equal(VideoProcessingStatus.Failed, job.Status);
        Assert.Contains("180", job.ErrorMessage);
        Assert.Equal(1, processor.Calls);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var video = await db.Videos.SingleAsync(item => item.Id == session.VideoId);
            Assert.Equal(VideoStatus.Failed, video.Status);
            Assert.NotEqual(VideoStatus.Ready, video.Status);
            Assert.Null(video.DurationSeconds);
            Assert.Equal(VideoContentType.Short, video.ContentType);

            // Повторных попыток нет: задача в терминальном состоянии.
            var storedJob = await db.VideoProcessingJobs.AsNoTracking().SingleAsync(item => item.Id == job.Id);
            Assert.Equal(VideoProcessingStatus.Failed, storedJob.Status);
            Assert.NotNull(storedJob.CompletedAt);
        }

        // Исходник сохранён для повторной попытки, HLS не сгенерирован.
        Assert.True(storage.Contains(session.StorageKey));
        Assert.False(storage.Contains(VideoStorageKeys.MasterPlaylist(session.VideoId)));
        Assert.False(storage.Contains(VideoStorageKeys.Thumbnail(session.VideoId)));

        // Видео не попадает в публичную выдачу.
        var publicResponse = await client.GetAsync($"/api/videos/{session.VideoId}");
        Assert.NotEqual(HttpStatusCode.OK, publicResponse.StatusCode);

        // Следующая задача не появляется — обработка не зациклилась.
        Assert.Null(await ClaimAndProcessNextAsync(factory));
    }

    [Fact]
    public async Task Processing_RegularVideoOver180Seconds_StillBecomesReady()
    {
        await using var baseFactory = new AuthApiFactory();
        var storage = new InMemoryMediaStorage();
        var processor = new FakeVideoProcessor { DurationSeconds = 600 };
        await using var factory = WithStorageAndProcessor(baseFactory, storage, processor);
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "video600");
        var categoryId = await AddCategoryAsync(factory);
        var session = await UploadAndCompleteWithTypeAsync(factory, client, storage, owner.AccessToken, categoryId, "Video");

        var job = await ClaimAndProcessNextAsync(factory);

        Assert.NotNull(job);
        Assert.Equal(VideoProcessingStatus.Completed, job.Status);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var video = await db.Videos.SingleAsync(item => item.Id == session.VideoId);
        Assert.Equal(VideoStatus.Ready, video.Status);
        Assert.Equal(VideoContentType.Video, video.ContentType);
        Assert.Equal(600, video.DurationSeconds);
    }

    private static async Task<CreatedSession> CreateUploadSessionWithTypeAsync(
        WebApplicationFactory<Program> factory,
        HttpClient client,
        string accessToken,
        Guid categoryId,
        string contentType,
        string? mimeType)
    {
        var payload = new Dictionary<string, object?>
        {
            ["categoryId"] = categoryId,
            ["fileName"] = "movie.mp4",
            ["contentType"] = contentType,
            ["fileSize"] = FileSizeTwoParts
        };
        if (mimeType != null)
        {
            payload["mimeType"] = mimeType;
        }

        var response = await SendJsonAsync(client, HttpMethod.Post, "/api/videos/uploads", accessToken, payload);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        var id = body.GetProperty("id").GetGuid();
        var videoId = body.GetProperty("videoId").GetGuid();

        var session = await GetSessionAsync(factory, id);
        return new CreatedSession(id, videoId, session.StorageUploadId, session.StorageKey);
    }

    private static async Task<CreatedSession> UploadAndCompleteWithTypeAsync(
        WebApplicationFactory<Program> factory,
        HttpClient client,
        InMemoryMediaStorage storage,
        string accessToken,
        Guid categoryId,
        string contentType)
    {
        var session = await CreateUploadSessionWithTypeAsync(factory, client, accessToken, categoryId, contentType, "video/mp4");
        storage.AddPart(session.StorageUploadId, 1, PartSize);
        storage.AddPart(session.StorageUploadId, 2, 1000);

        var complete = await SendAuthorizedAsync(
            client,
            HttpMethod.Post,
            $"/api/videos/uploads/{session.Id}/complete",
            accessToken);
        Assert.Equal(HttpStatusCode.OK, complete.StatusCode);

        var sourceBytes = Encoding.UTF8.GetBytes("fake-source-video-bytes");
        await storage.SaveAsync(session.StorageKey, new MemoryStream(sourceBytes), "video/mp4");
        return session;
    }
}
