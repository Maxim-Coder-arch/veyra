using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace Backend.Tests;

public partial class VideoUploadFlowTests
{
    private const string Password = "StrongPassword123456";
    private const long PartSize = 32L * 1024 * 1024;
    private const long FileSizeTwoParts = PartSize + 1000;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task CreateUpload_Returns_Session_And_Creates_Private_Draft()
    {
        await using var baseFactory = new AuthApiFactory();
        var storage = new InMemoryMediaStorage();
        await using var factory = WithStorage(baseFactory, storage);
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "uploadowner");
        var categoryId = await AddCategoryAsync(factory);

        var response = await CreateUploadAsync(client, owner.AccessToken, categoryId, FileSizeTwoParts);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        var sessionId = body.GetProperty("id").GetGuid();
        var videoId = body.GetProperty("videoId").GetGuid();
        Assert.Equal("Initiated", body.GetProperty("status").GetString());
        Assert.Equal(PartSize, body.GetProperty("partSize").GetInt64());
        Assert.Equal(2, body.GetProperty("totalParts").GetInt32());
        Assert.Equal(FileSizeTwoParts, body.GetProperty("fileSize").GetInt64());
        Assert.Empty(body.GetProperty("uploadedParts").EnumerateArray());

        var expiresAt = body.GetProperty("expiresAt").GetDateTime();
        Assert.InRange(expiresAt, DateTime.UtcNow.AddHours(23), DateTime.UtcNow.AddHours(25));

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var video = await db.Videos.SingleAsync(v => v.Id == videoId);
            Assert.Equal(owner.UserId, video.AuthorId);
            Assert.Equal(VideoStatus.Uploading, video.Status);
            Assert.Equal(VideoVisibility.Private, video.Visibility);
            Assert.Equal($"videos/{videoId}/source/original", video.OriginalFileKey);
            Assert.Equal(FileSizeTwoParts, video.FileSizeBytes);
            Assert.Equal(categoryId, video.CategoryId);

            var session = await db.VideoUploadSessions.SingleAsync(s => s.Id == sessionId);
            Assert.Equal(videoId, session.VideoId);
            Assert.Equal(owner.UserId, session.UserId);
            Assert.Equal(VideoUploadStatus.Initiated, session.Status);
            Assert.Equal("upload-1", session.StorageUploadId);
            Assert.Equal(video.OriginalFileKey, session.StorageKey);
            Assert.Equal("movie.mp4", session.FileName);
            Assert.Equal("video/mp4", session.ContentType);
        }

        var state = await SendAuthorizedAsync(client, HttpMethod.Get, $"/api/videos/uploads/{sessionId}", owner.AccessToken);
        Assert.Equal(HttpStatusCode.OK, state.StatusCode);
        var stateBody = await state.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal("Initiated", stateBody.GetProperty("status").GetString());
        Assert.Empty(stateBody.GetProperty("uploadedParts").EnumerateArray());
    }

    [Fact]
    public async Task CreateUpload_Accepts_File_Up_To_10Gb()
    {
        await using var baseFactory = new AuthApiFactory();
        var storage = new InMemoryMediaStorage();
        await using var factory = WithStorage(baseFactory, storage);
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "uploadlarge");
        var categoryId = await AddCategoryAsync(factory);

        var fiveGb = 5L * 1024 * 1024 * 1024;
        var response = await CreateUploadAsync(client, owner.AccessToken, categoryId, fiveGb);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal(fiveGb, body.GetProperty("fileSize").GetInt64());
        Assert.Equal((int)(fiveGb / PartSize), body.GetProperty("totalParts").GetInt32());

        var tenGb = 10L * 1024 * 1024 * 1024;
        var maxResponse = await CreateUploadAsync(client, owner.AccessToken, categoryId, tenGb);
        Assert.Equal(HttpStatusCode.Created, maxResponse.StatusCode);

        var maxBody = await maxResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal(tenGb, maxBody.GetProperty("fileSize").GetInt64());
        Assert.Equal((int)(tenGb / PartSize), maxBody.GetProperty("totalParts").GetInt32());
    }

    [Fact]
    public async Task CreateUpload_Requires_Authorization()
    {
        await using var baseFactory = new AuthApiFactory();
        await using var factory = WithStorage(baseFactory, new InMemoryMediaStorage());
        using var client = CreateClient(factory);

        var response = await client.PostAsJsonAsync("/api/videos/uploads", new
        {
            fileName = "movie.mp4",
            contentType = "video/mp4",
            fileSize = FileSizeTwoParts
        });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CreateUpload_Validates_Request()
    {
        await using var baseFactory = new AuthApiFactory();
        var storage = new InMemoryMediaStorage();
        await using var factory = WithStorage(baseFactory, storage);
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "uploadvalidator");
        var categoryId = await AddCategoryAsync(factory);

        var zeroSize = await CreateUploadAsync(client, owner.AccessToken, categoryId, 0);
        Assert.Equal(HttpStatusCode.BadRequest, zeroSize.StatusCode);

        var tooLarge = await CreateUploadAsync(client, owner.AccessToken, categoryId, 10L * 1024 * 1024 * 1024 + 1);
        Assert.Equal(HttpStatusCode.BadRequest, tooLarge.StatusCode);

        var wrongType = await CreateUploadAsync(client, owner.AccessToken, categoryId, 1000, contentType: "text/plain");
        Assert.Equal(HttpStatusCode.BadRequest, wrongType.StatusCode);

        var badName = await CreateUploadAsync(client, owner.AccessToken, categoryId, 1000, fileName: "../evil.mp4");
        Assert.Equal(HttpStatusCode.BadRequest, badName.StatusCode);

        var emptyName = await CreateUploadAsync(client, owner.AccessToken, categoryId, 1000, fileName: " ");
        Assert.Equal(HttpStatusCode.BadRequest, emptyName.StatusCode);

        var unknownCategory = await CreateUploadAsync(client, owner.AccessToken, Guid.NewGuid(), 1000);
        Assert.Equal(HttpStatusCode.BadRequest, unknownCategory.StatusCode);

        var longTitle = await CreateUploadAsync(client, owner.AccessToken, categoryId, 1000, title: new string('a', 201));
        Assert.Equal(HttpStatusCode.BadRequest, longTitle.StatusCode);

        Assert.Equal(0, storage.InitiateCalls);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.False(await db.VideoUploadSessions.AnyAsync());
        Assert.False(await db.Videos.AnyAsync());
    }

    [Fact]
    public async Task PartUrls_Return_Urls_For_Valid_Parts_And_Reject_Invalid_Numbers()
    {
        await using var baseFactory = new AuthApiFactory();
        var storage = new InMemoryMediaStorage();
        await using var factory = WithStorage(baseFactory, storage);
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "uploadurls");
        var categoryId = await AddCategoryAsync(factory);
        var session = await CreateUploadSessionAsync(factory, client, owner.AccessToken, categoryId, FileSizeTwoParts);

        var response = await SendJsonAsync(
            client,
            HttpMethod.Post,
            $"/api/videos/uploads/{session.Id}/parts/urls",
            owner.AccessToken,
            new { partNumbers = new[] { 1, 2 } });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var urls = await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal(2, urls.GetArrayLength());
        Assert.Equal(1, urls[0].GetProperty("partNumber").GetInt32());
        Assert.Contains($"uploadId={session.StorageUploadId}", urls[0].GetProperty("url").GetString());
        Assert.Contains("partNumber=1", urls[0].GetProperty("url").GetString());
        Assert.Equal(2, urls[1].GetProperty("partNumber").GetInt32());
        Assert.Contains("partNumber=2", urls[1].GetProperty("url").GetString());

        var expiresAt = urls[0].GetProperty("expiresAt").GetDateTime();
        Assert.InRange(expiresAt, DateTime.UtcNow.AddMinutes(14), DateTime.UtcNow.AddMinutes(16));

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var stored = await db.VideoUploadSessions.SingleAsync(s => s.Id == session.Id);
            Assert.Equal(VideoUploadStatus.Uploading, stored.Status);
        }

        var zeroPart = await SendJsonAsync(
            client, HttpMethod.Post, $"/api/videos/uploads/{session.Id}/parts/urls", owner.AccessToken,
            new { partNumbers = new[] { 0 } });
        Assert.Equal(HttpStatusCode.BadRequest, zeroPart.StatusCode);

        var tooBigPart = await SendJsonAsync(
            client, HttpMethod.Post, $"/api/videos/uploads/{session.Id}/parts/urls", owner.AccessToken,
            new { partNumbers = new[] { 3 } });
        Assert.Equal(HttpStatusCode.BadRequest, tooBigPart.StatusCode);

        var duplicateParts = await SendJsonAsync(
            client, HttpMethod.Post, $"/api/videos/uploads/{session.Id}/parts/urls", owner.AccessToken,
            new { partNumbers = new[] { 1, 1 } });
        Assert.Equal(HttpStatusCode.BadRequest, duplicateParts.StatusCode);

        var emptyParts = await SendJsonAsync(
            client, HttpMethod.Post, $"/api/videos/uploads/{session.Id}/parts/urls", owner.AccessToken,
            new { partNumbers = Array.Empty<int>() });
        Assert.Equal(HttpStatusCode.BadRequest, emptyParts.StatusCode);
    }

    [Fact]
    public async Task Foreign_User_Cannot_Access_Upload_Session()
    {
        await using var baseFactory = new AuthApiFactory();
        var storage = new InMemoryMediaStorage();
        await using var factory = WithStorage(baseFactory, storage);
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "uploadowner2");
        var stranger = await RegisterAsync(client, "uploadstranger");
        var categoryId = await AddCategoryAsync(factory);
        var session = await CreateUploadSessionAsync(factory, client, owner.AccessToken, categoryId, FileSizeTwoParts);
        storage.AddPart(session.StorageUploadId, 1, PartSize);
        storage.AddPart(session.StorageUploadId, 2, 1000);

        var state = await SendAuthorizedAsync(client, HttpMethod.Get, $"/api/videos/uploads/{session.Id}", stranger.AccessToken);
        Assert.Equal(HttpStatusCode.NotFound, state.StatusCode);

        var urls = await SendJsonAsync(
            client, HttpMethod.Post, $"/api/videos/uploads/{session.Id}/parts/urls", stranger.AccessToken,
            new { partNumbers = new[] { 1 } });
        Assert.Equal(HttpStatusCode.NotFound, urls.StatusCode);

        var complete = await SendAuthorizedAsync(client, HttpMethod.Post, $"/api/videos/uploads/{session.Id}/complete", stranger.AccessToken);
        Assert.Equal(HttpStatusCode.NotFound, complete.StatusCode);

        var cancel = await SendAuthorizedAsync(client, HttpMethod.Delete, $"/api/videos/uploads/{session.Id}", stranger.AccessToken);
        Assert.Equal(HttpStatusCode.NotFound, cancel.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var stored = await db.VideoUploadSessions.SingleAsync(s => s.Id == session.Id);
        Assert.Equal(VideoUploadStatus.Initiated, stored.Status);
        Assert.Empty(storage.AbortedUploadIds);
        Assert.Empty(storage.CompletedKeys);
    }

    [Fact]
    public async Task GetState_Restores_Uploaded_Parts_From_Storage()
    {
        await using var baseFactory = new AuthApiFactory();
        var storage = new InMemoryMediaStorage();
        await using var factory = WithStorage(baseFactory, storage);
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "uploadstate");
        var categoryId = await AddCategoryAsync(factory);
        var session = await CreateUploadSessionAsync(factory, client, owner.AccessToken, categoryId, FileSizeTwoParts);

        storage.AddPart(session.StorageUploadId, 2, 1000);
        storage.AddPart(session.StorageUploadId, 1, PartSize);

        var state = await SendAuthorizedAsync(client, HttpMethod.Get, $"/api/videos/uploads/{session.Id}", owner.AccessToken);
        Assert.Equal(HttpStatusCode.OK, state.StatusCode);

        var body = await state.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal("Uploading", body.GetProperty("status").GetString());
        var parts = body.GetProperty("uploadedParts");
        Assert.Equal(2, parts.GetArrayLength());
        Assert.Equal(1, parts[0].GetProperty("partNumber").GetInt32());
        Assert.Equal(PartSize, parts[0].GetProperty("size").GetInt64());
        Assert.Equal(2, parts[1].GetProperty("partNumber").GetInt32());
        Assert.Equal(1000, parts[1].GetProperty("size").GetInt64());
    }

    [Fact]
    public async Task Complete_Validates_All_Parts_And_Sizes_Then_Completes()
    {
        await using var baseFactory = new AuthApiFactory();
        var storage = new InMemoryMediaStorage();
        await using var factory = WithStorage(baseFactory, storage);
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "uploadcomplete");
        var categoryId = await AddCategoryAsync(factory);
        var session = await CreateUploadSessionAsync(factory, client, owner.AccessToken, categoryId, FileSizeTwoParts);

        // Частей ещё нет.
        var noParts = await SendAuthorizedAsync(client, HttpMethod.Post, $"/api/videos/uploads/{session.Id}/complete", owner.AccessToken);
        Assert.Equal(HttpStatusCode.BadRequest, noParts.StatusCode);

        // Загружена только первая часть.
        storage.AddPart(session.StorageUploadId, 1, PartSize);
        var missingPart = await SendAuthorizedAsync(client, HttpMethod.Post, $"/api/videos/uploads/{session.Id}/complete", owner.AccessToken);
        Assert.Equal(HttpStatusCode.BadRequest, missingPart.StatusCode);

        // Последняя часть неверного размера.
        storage.AddPart(session.StorageUploadId, 2, 500);
        var wrongSize = await SendAuthorizedAsync(client, HttpMethod.Post, $"/api/videos/uploads/{session.Id}/complete", owner.AccessToken);
        Assert.Equal(HttpStatusCode.BadRequest, wrongSize.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var stored = await db.VideoUploadSessions.SingleAsync(s => s.Id == session.Id);
            Assert.Equal(VideoUploadStatus.Uploading, stored.Status);
            Assert.Null(stored.CompletedAt);
        }

        // Исправляем размер последней части.
        storage.AddPart(session.StorageUploadId, 2, 1000);
        var completed = await SendAuthorizedAsync(client, HttpMethod.Post, $"/api/videos/uploads/{session.Id}/complete", owner.AccessToken);
        Assert.Equal(HttpStatusCode.OK, completed.StatusCode);

        var body = await completed.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal("Completed", body.GetProperty("status").GetString());
        Assert.NotEqual(JsonValueKind.Null, body.GetProperty("completedAt").ValueKind);
        Assert.Equal(2, body.GetProperty("uploadedParts").GetArrayLength());

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var stored = await db.VideoUploadSessions.SingleAsync(s => s.Id == session.Id);
            Assert.Equal(VideoUploadStatus.Completed, stored.Status);
            Assert.NotNull(stored.CompletedAt);

            // Черновик видео остаётся невидимым для других и переходит в обработку.
            var video = await db.Videos.SingleAsync(v => v.Id == session.VideoId);
            Assert.Equal(VideoStatus.Processing, video.Status);
            Assert.Equal(VideoVisibility.Private, video.Visibility);
            Assert.Equal(session.StorageKey, video.OriginalFileKey);
            Assert.Equal(FileSizeTwoParts, video.FileSizeBytes);

            var job = await db.VideoProcessingJobs.SingleAsync(item => item.VideoId == session.VideoId);
            Assert.Equal(VideoProcessingStatus.Pending, job.Status);
            Assert.Equal(0, job.Attempts);
            Assert.Null(job.StartedAt);
            Assert.Null(job.CompletedAt);
        }

        Assert.Single(storage.CompletedKeys);

        // Повторное завершение запрещено и не создаёт дублирующее задание обработки.
        var repeated = await SendAuthorizedAsync(client, HttpMethod.Post, $"/api/videos/uploads/{session.Id}/complete", owner.AccessToken);
        Assert.Equal(HttpStatusCode.Conflict, repeated.StatusCode);
        Assert.Equal(1, storage.CompleteCalls);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            Assert.Equal(1, await db.VideoProcessingJobs.CountAsync(item => item.VideoId == session.VideoId));
        }

        // После завершения ссылки на части не выдаются.
        var urlsAfterComplete = await SendJsonAsync(
            client, HttpMethod.Post, $"/api/videos/uploads/{session.Id}/parts/urls", owner.AccessToken,
            new { partNumbers = new[] { 1 } });
        Assert.Equal(HttpStatusCode.Conflict, urlsAfterComplete.StatusCode);
    }

    [Fact]
    public async Task Cancel_Aborts_Storage_And_Is_Idempotent()
    {
        await using var baseFactory = new AuthApiFactory();
        var storage = new InMemoryMediaStorage();
        await using var factory = WithStorage(baseFactory, storage);
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "uploadcancel");
        var categoryId = await AddCategoryAsync(factory);
        var session = await CreateUploadSessionAsync(factory, client, owner.AccessToken, categoryId, FileSizeTwoParts);

        var cancel = await SendAuthorizedAsync(client, HttpMethod.Delete, $"/api/videos/uploads/{session.Id}", owner.AccessToken);
        Assert.Equal(HttpStatusCode.OK, cancel.StatusCode);
        Assert.Contains(session.StorageUploadId, storage.AbortedUploadIds);

        var cancelAgain = await SendAuthorizedAsync(client, HttpMethod.Delete, $"/api/videos/uploads/{session.Id}", owner.AccessToken);
        Assert.Equal(HttpStatusCode.OK, cancelAgain.StatusCode);
        Assert.Single(storage.AbortedUploadIds);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var stored = await db.VideoUploadSessions.SingleAsync(s => s.Id == session.Id);
            Assert.Equal(VideoUploadStatus.Cancelled, stored.Status);

            var video = await db.Videos.SingleAsync(v => v.Id == session.VideoId);
            Assert.Equal(VideoStatus.Failed, video.Status);
        }

        var state = await SendAuthorizedAsync(client, HttpMethod.Get, $"/api/videos/uploads/{session.Id}", owner.AccessToken);
        Assert.Equal(HttpStatusCode.OK, state.StatusCode);
        var stateBody = await state.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal("Cancelled", stateBody.GetProperty("status").GetString());

        var urls = await SendJsonAsync(
            client, HttpMethod.Post, $"/api/videos/uploads/{session.Id}/parts/urls", owner.AccessToken,
            new { partNumbers = new[] { 1 } });
        Assert.Equal(HttpStatusCode.Conflict, urls.StatusCode);

        var complete = await SendAuthorizedAsync(client, HttpMethod.Post, $"/api/videos/uploads/{session.Id}/complete", owner.AccessToken);
        Assert.Equal(HttpStatusCode.Conflict, complete.StatusCode);
    }

    [Fact]
    public async Task Expired_Session_Is_Marked_Expired_And_Rejected()
    {
        await using var baseFactory = new AuthApiFactory();
        var storage = new InMemoryMediaStorage();
        await using var factory = WithStorage(baseFactory, storage);
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "uploadexpired");
        var categoryId = await AddCategoryAsync(factory);

        // Просроченная сессия при запросе ссылок на части.
        var sessionForUrls = await CreateUploadSessionAsync(factory, client, owner.AccessToken, categoryId, FileSizeTwoParts);
        await ExpireSessionAsync(factory, sessionForUrls.Id);

        var urls = await SendJsonAsync(
            client, HttpMethod.Post, $"/api/videos/uploads/{sessionForUrls.Id}/parts/urls", owner.AccessToken,
            new { partNumbers = new[] { 1 } });
        Assert.Equal(HttpStatusCode.Conflict, urls.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var stored = await db.VideoUploadSessions.SingleAsync(s => s.Id == sessionForUrls.Id);
            Assert.Equal(VideoUploadStatus.Expired, stored.Status);
        }

        Assert.Contains(sessionForUrls.StorageUploadId, storage.AbortedUploadIds);

        // Просроченная сессия при запросе состояния.
        var sessionForState = await CreateUploadSessionAsync(factory, client, owner.AccessToken, categoryId, FileSizeTwoParts);
        await ExpireSessionAsync(factory, sessionForState.Id);

        var state = await SendAuthorizedAsync(client, HttpMethod.Get, $"/api/videos/uploads/{sessionForState.Id}", owner.AccessToken);
        Assert.Equal(HttpStatusCode.OK, state.StatusCode);
        var stateBody = await state.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal("Expired", stateBody.GetProperty("status").GetString());

        // Просроченная сессия при завершении.
        var sessionForComplete = await CreateUploadSessionAsync(factory, client, owner.AccessToken, categoryId, FileSizeTwoParts);
        await ExpireSessionAsync(factory, sessionForComplete.Id);

        var complete = await SendAuthorizedAsync(client, HttpMethod.Post, $"/api/videos/uploads/{sessionForComplete.Id}/complete", owner.AccessToken);
        Assert.Equal(HttpStatusCode.Conflict, complete.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var stored = await db.VideoUploadSessions.SingleAsync(s => s.Id == sessionForComplete.Id);
            Assert.Equal(VideoUploadStatus.Expired, stored.Status);
        }
    }

    [Fact]
    public async Task Storage_Errors_Return_ServiceUnavailable()
    {
        await using var baseFactory = new AuthApiFactory();
        var storage = new InMemoryMediaStorage();
        await using var factory = WithStorage(baseFactory, storage);
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "uploaderrors");
        var categoryId = await AddCategoryAsync(factory);

        // Ошибка начала загрузки в хранилище: черновик не создаётся.
        storage.InitiateError = new MediaStorageException("storage is down");
        var failedCreate = await CreateUploadAsync(client, owner.AccessToken, categoryId, FileSizeTwoParts);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, failedCreate.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            Assert.False(await db.VideoUploadSessions.AnyAsync());
            Assert.False(await db.Videos.AnyAsync());
        }

        storage.InitiateError = null;
        var session = await CreateUploadSessionAsync(factory, client, owner.AccessToken, categoryId, FileSizeTwoParts);

        // Хранилище не поддерживает прямые ссылки на части.
        storage.SupportsPartUrls = false;
        var unsupported = await SendJsonAsync(
            client, HttpMethod.Post, $"/api/videos/uploads/{session.Id}/parts/urls", owner.AccessToken,
            new { partNumbers = new[] { 1 } });
        Assert.Equal(HttpStatusCode.ServiceUnavailable, unsupported.StatusCode);
        storage.SupportsPartUrls = true;

        // Ошибка выдачи ссылки.
        storage.PartUrlError = new MediaStorageException("presign failed");
        var presignError = await SendJsonAsync(
            client, HttpMethod.Post, $"/api/videos/uploads/{session.Id}/parts/urls", owner.AccessToken,
            new { partNumbers = new[] { 1 } });
        Assert.Equal(HttpStatusCode.ServiceUnavailable, presignError.StatusCode);
        storage.PartUrlError = null;

        // Ошибка чтения состояния из хранилища.
        storage.ListError = new MediaStorageException("list failed");
        var stateError = await SendAuthorizedAsync(client, HttpMethod.Get, $"/api/videos/uploads/{session.Id}", owner.AccessToken);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, stateError.StatusCode);
        storage.ListError = null;

        // Ошибка завершения в хранилище: сессия возвращается в активное состояние, повтор возможен.
        storage.AddPart(session.StorageUploadId, 1, PartSize);
        storage.AddPart(session.StorageUploadId, 2, 1000);
        storage.CompleteError = new MediaStorageException("complete failed");
        var completeError = await SendAuthorizedAsync(client, HttpMethod.Post, $"/api/videos/uploads/{session.Id}/complete", owner.AccessToken);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, completeError.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var stored = await db.VideoUploadSessions.SingleAsync(s => s.Id == session.Id);
            Assert.Equal(VideoUploadStatus.Uploading, stored.Status);
        }

        storage.CompleteError = null;
        var retried = await SendAuthorizedAsync(client, HttpMethod.Post, $"/api/videos/uploads/{session.Id}/complete", owner.AccessToken);
        Assert.Equal(HttpStatusCode.OK, retried.StatusCode);

        // Ошибка прерывания загрузки при отмене: сессия уже отменена, повторная отмена доводит очистку в хранилище.
        var sessionForCancel = await CreateUploadSessionAsync(factory, client, owner.AccessToken, categoryId, FileSizeTwoParts);
        storage.AbortError = new MediaStorageException("abort failed");
        var cancelError = await SendAuthorizedAsync(client, HttpMethod.Delete, $"/api/videos/uploads/{sessionForCancel.Id}", owner.AccessToken);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, cancelError.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var stored = await db.VideoUploadSessions.SingleAsync(s => s.Id == sessionForCancel.Id);
            Assert.Equal(VideoUploadStatus.Cancelled, stored.Status);
        }

        storage.AbortError = null;
        var cancelRetry = await SendAuthorizedAsync(client, HttpMethod.Delete, $"/api/videos/uploads/{sessionForCancel.Id}", owner.AccessToken);
        Assert.Equal(HttpStatusCode.OK, cancelRetry.StatusCode);
        Assert.Contains(sessionForCancel.StorageUploadId, storage.AbortedUploadIds);
    }

    [Fact]
    public async Task Complete_Marks_Session_Failed_When_Upload_Is_Missing_In_Storage()
    {
        await using var baseFactory = new AuthApiFactory();
        var storage = new InMemoryMediaStorage();
        await using var factory = WithStorage(baseFactory, storage);
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "uploadmissing");
        var categoryId = await AddCategoryAsync(factory);
        var session = await CreateUploadSessionAsync(factory, client, owner.AccessToken, categoryId, FileSizeTwoParts);

        // Загрузку удалили в хранилище (например, lifecycle-правилом).
        await storage.AbortMultipartUploadAsync(session.StorageKey, session.StorageUploadId);

        var complete = await SendAuthorizedAsync(client, HttpMethod.Post, $"/api/videos/uploads/{session.Id}/complete", owner.AccessToken);
        Assert.Equal(HttpStatusCode.Conflict, complete.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var stored = await db.VideoUploadSessions.SingleAsync(s => s.Id == session.Id);
            Assert.Equal(VideoUploadStatus.Failed, stored.Status);
        }
    }

    [Fact]
    public async Task Complete_Recovers_After_Database_Failure_Following_Storage_Complete()
    {
        await using var baseFactory = new AuthApiFactory();
        var storage = new InMemoryMediaStorage();
        var interceptor = new FailCompletedSessionSaveInterceptor();
        await using var factory = WithStorage(baseFactory, storage, interceptor);
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "uploadrecovery");
        var categoryId = await AddCategoryAsync(factory);
        var session = await CreateUploadSessionAsync(factory, client, owner.AccessToken, categoryId, FileSizeTwoParts);
        storage.AddPart(session.StorageUploadId, 1, PartSize);
        storage.AddPart(session.StorageUploadId, 2, 1000);

        // Хранилище завершило загрузку, но сохранение результата в БД упало.
        var firstAttempt = await SendAuthorizedAsync(client, HttpMethod.Post, $"/api/videos/uploads/{session.Id}/complete", owner.AccessToken);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, firstAttempt.StatusCode);
        Assert.Equal(1, interceptor.Failures);
        Assert.Single(storage.CompletedKeys);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var stored = await db.VideoUploadSessions.SingleAsync(s => s.Id == session.Id);
            Assert.Equal(VideoUploadStatus.Completing, stored.Status);
            Assert.Null(stored.CompletedAt);
        }

        // Повторный запрос видит готовый объект в хранилище и фиксирует завершение.
        var retry = await SendAuthorizedAsync(client, HttpMethod.Post, $"/api/videos/uploads/{session.Id}/complete", owner.AccessToken);
        Assert.Equal(HttpStatusCode.OK, retry.StatusCode);

        var body = await retry.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal("Completed", body.GetProperty("status").GetString());

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var stored = await db.VideoUploadSessions.SingleAsync(s => s.Id == session.Id);
            Assert.Equal(VideoUploadStatus.Completed, stored.Status);
            Assert.NotNull(stored.CompletedAt);

            var video = await db.Videos.SingleAsync(v => v.Id == session.VideoId);
            Assert.Equal(session.StorageKey, video.OriginalFileKey);
            Assert.Equal(FileSizeTwoParts, video.FileSizeBytes);
            Assert.Equal(VideoStatus.Processing, video.Status);
            Assert.Equal(1, await db.VideoProcessingJobs.CountAsync(item => item.VideoId == session.VideoId));
        }
    }

    [Fact]
    public async Task Complete_Saves_Session_Video_And_Job_Atomically_And_Recovers_After_Failure()
    {
        await using var baseFactory = new AuthApiFactory();
        var storage = new InMemoryMediaStorage();
        var interceptor = new FailProcessingJobSaveInterceptor();
        await using var factory = WithStorage(baseFactory, storage, interceptor);
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "uploadatomic");
        var categoryId = await AddCategoryAsync(factory);
        var session = await CreateUploadSessionAsync(factory, client, owner.AccessToken, categoryId, FileSizeTwoParts);
        storage.AddPart(session.StorageUploadId, 1, PartSize);
        storage.AddPart(session.StorageUploadId, 2, 1000);

        // Хранилище завершило загрузку, но единая транзакция сохранения результата упала
        // при добавлении задания обработки.
        var firstAttempt = await SendAuthorizedAsync(client, HttpMethod.Post, $"/api/videos/uploads/{session.Id}/complete", owner.AccessToken);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, firstAttempt.StatusCode);
        Assert.Equal(1, interceptor.Failures);
        Assert.Single(storage.CompletedKeys);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var stored = await db.VideoUploadSessions.SingleAsync(s => s.Id == session.Id);
            Assert.Equal(VideoUploadStatus.Completing, stored.Status);
            Assert.Null(stored.CompletedAt);

            var video = await db.Videos.SingleAsync(v => v.Id == session.VideoId);
            Assert.Equal(VideoStatus.Uploading, video.Status);
            Assert.Equal(session.StorageKey, video.OriginalFileKey);

            Assert.False(await db.VideoProcessingJobs.AnyAsync(item => item.VideoId == session.VideoId));
        }

        // Повторный запрос видит завершённый объект в хранилище и фиксирует все изменения целиком.
        var retry = await SendAuthorizedAsync(client, HttpMethod.Post, $"/api/videos/uploads/{session.Id}/complete", owner.AccessToken);
        Assert.Equal(HttpStatusCode.OK, retry.StatusCode);
        Assert.Equal(1, storage.CompleteCalls);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var stored = await db.VideoUploadSessions.SingleAsync(s => s.Id == session.Id);
            Assert.Equal(VideoUploadStatus.Completed, stored.Status);
            Assert.NotNull(stored.CompletedAt);

            var video = await db.Videos.SingleAsync(v => v.Id == session.VideoId);
            Assert.Equal(VideoStatus.Processing, video.Status);
            Assert.Equal(session.StorageKey, video.OriginalFileKey);
            Assert.Equal(FileSizeTwoParts, video.FileSizeBytes);

            var job = await db.VideoProcessingJobs.SingleAsync(item => item.VideoId == session.VideoId);
            Assert.Equal(VideoProcessingStatus.Pending, job.Status);
            Assert.Equal(0, job.Attempts);
        }
    }

    [Fact]
    public async Task MyUploads_Returns_Only_Active_Sessions_Of_Current_User()
    {
        await using var baseFactory = new AuthApiFactory();
        var storage = new InMemoryMediaStorage();
        await using var factory = WithStorage(baseFactory, storage);
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "uploadmyowner");
        var stranger = await RegisterAsync(client, "uploadmystranger");
        var categoryId = await AddCategoryAsync(factory);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/videos/uploads/my")).StatusCode);

        var active = await CreateUploadSessionAsync(factory, client, owner.AccessToken, categoryId, FileSizeTwoParts);
        var cancelled = await CreateUploadSessionAsync(factory, client, owner.AccessToken, categoryId, FileSizeTwoParts);
        var expired = await CreateUploadSessionAsync(factory, client, owner.AccessToken, categoryId, FileSizeTwoParts);
        var completing = await CreateUploadSessionAsync(factory, client, owner.AccessToken, categoryId, FileSizeTwoParts);
        var strangerSession = await CreateUploadSessionAsync(factory, client, stranger.AccessToken, categoryId, FileSizeTwoParts);

        // active переводим в Uploading запросом ссылок на части.
        var urls = await SendJsonAsync(
            client,
            HttpMethod.Post,
            $"/api/videos/uploads/{active.Id}/parts/urls",
            owner.AccessToken,
            new { partNumbers = new[] { 1 } });
        Assert.Equal(HttpStatusCode.OK, urls.StatusCode);

        var cancel = await SendAuthorizedAsync(client, HttpMethod.Delete, $"/api/videos/uploads/{cancelled.Id}", owner.AccessToken);
        Assert.Equal(HttpStatusCode.OK, cancel.StatusCode);

        await ExpireSessionAsync(factory, expired.Id);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var stored = await db.VideoUploadSessions.SingleAsync(s => s.Id == completing.Id);
            stored.Status = VideoUploadStatus.Completing;
            await db.SaveChangesAsync();
        }

        var response = await SendAuthorizedAsync(client, HttpMethod.Get, "/api/videos/uploads/my", owner.AccessToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var raw = await response.Content.ReadAsStringAsync();
        var items = (await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions)).EnumerateArray().ToList();
        var ids = items.Select(item => item.GetProperty("id").GetGuid()).ToList();

        Assert.Equal(2, items.Count);
        Assert.Contains(active.Id, ids);
        Assert.Contains(completing.Id, ids);
        Assert.DoesNotContain(cancelled.Id, ids);
        Assert.DoesNotContain(expired.Id, ids);
        Assert.DoesNotContain(strangerSession.Id, ids);

        var activeItem = items.Single(item => item.GetProperty("id").GetGuid() == active.Id);
        Assert.Equal(active.VideoId, activeItem.GetProperty("videoId").GetGuid());
        Assert.Equal("Uploading", activeItem.GetProperty("status").GetString());
        Assert.Equal("movie.mp4", activeItem.GetProperty("fileName").GetString());
        Assert.Equal(FileSizeTwoParts, activeItem.GetProperty("fileSize").GetInt64());
        Assert.Equal(JsonValueKind.String, activeItem.GetProperty("createdAt").ValueKind);
        Assert.Equal(JsonValueKind.String, activeItem.GetProperty("expiresAt").ValueKind);

        var completingItem = items.Single(item => item.GetProperty("id").GetGuid() == completing.Id);
        Assert.Equal("Completing", completingItem.GetProperty("status").GetString());

        // Внутренние данные хранилища и multipart-загрузки не раскрываются.
        Assert.DoesNotContain("storageKey", raw, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("storageUploadId", raw, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("uploadId", raw, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(active.StorageUploadId, raw);
        Assert.DoesNotContain(active.StorageKey, raw);

        // Изоляция между пользователями: каждый видит только свои сессии.
        var strangerResponse = await SendAuthorizedAsync(client, HttpMethod.Get, "/api/videos/uploads/my", stranger.AccessToken);
        Assert.Equal(HttpStatusCode.OK, strangerResponse.StatusCode);
        var strangerItems = (await strangerResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions)).EnumerateArray().ToList();
        var strangerItem = Assert.Single(strangerItems);
        Assert.Equal(strangerSession.Id, strangerItem.GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task Complete_Racing_With_Cancel_Does_Not_Complete_Cancelled_Session()
    {
        await using var baseFactory = new AuthApiFactory();
        var storage = new InMemoryMediaStorage();
        await using var factory = WithStorage(baseFactory, storage);
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "uploadracecancel");
        var categoryId = await AddCategoryAsync(factory);
        var session = await CreateUploadSessionAsync(factory, client, owner.AccessToken, categoryId, FileSizeTwoParts);
        storage.AddPart(session.StorageUploadId, 1, PartSize);
        storage.AddPart(session.StorageUploadId, 2, 1000);

        // Complete прочитал части из хранилища, но ещё не перешёл в Completing.
        storage.ListPartsGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var completeTask = SendAuthorizedAsync(client, HttpMethod.Post, $"/api/videos/uploads/{session.Id}/complete", owner.AccessToken);
        await storage.ListPartsStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));

        // Отмена успевает первой: сессия атомарно становится Cancelled, загрузка прерывается.
        var cancelResponse = await SendAuthorizedAsync(client, HttpMethod.Delete, $"/api/videos/uploads/{session.Id}", owner.AccessToken);
        Assert.Equal(HttpStatusCode.OK, cancelResponse.StatusCode);

        storage.ListPartsGate.TrySetResult();
        var completeResponse = await completeTask.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(HttpStatusCode.Conflict, completeResponse.StatusCode);

        Assert.Equal(0, storage.CompleteCalls);
        Assert.Empty(storage.CompletedKeys);
        Assert.Contains(session.StorageUploadId, storage.AbortedUploadIds);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var stored = await db.VideoUploadSessions.SingleAsync(s => s.Id == session.Id);
            Assert.Equal(VideoUploadStatus.Cancelled, stored.Status);
        }
    }

    [Fact]
    public async Task Cancel_Racing_With_Complete_Cannot_Abort_Completing_Session()
    {
        await using var baseFactory = new AuthApiFactory();
        var storage = new InMemoryMediaStorage();
        await using var factory = WithStorage(baseFactory, storage);
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "uploadracecomplete");
        var categoryId = await AddCategoryAsync(factory);
        var session = await CreateUploadSessionAsync(factory, client, owner.AccessToken, categoryId, FileSizeTwoParts);
        storage.AddPart(session.StorageUploadId, 1, PartSize);
        storage.AddPart(session.StorageUploadId, 2, 1000);

        // Complete уже перевёл сессию в Completing и выполняет завершение в хранилище.
        storage.CompleteGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var completeTask = SendAuthorizedAsync(client, HttpMethod.Post, $"/api/videos/uploads/{session.Id}/complete", owner.AccessToken);
        await storage.CompleteStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));

        // Обычная отмена сессии в Completing запрещена и не прерывает загрузку в хранилище.
        var cancelResponse = await SendAuthorizedAsync(client, HttpMethod.Delete, $"/api/videos/uploads/{session.Id}", owner.AccessToken);
        Assert.Equal(HttpStatusCode.Conflict, cancelResponse.StatusCode);
        Assert.Empty(storage.AbortedUploadIds);

        storage.CompleteGate.TrySetResult();
        var completeResponse = await completeTask.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(HttpStatusCode.OK, completeResponse.StatusCode);

        Assert.Equal(1, storage.CompleteCalls);
        Assert.Single(storage.CompletedKeys);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var stored = await db.VideoUploadSessions.SingleAsync(s => s.Id == session.Id);
            Assert.Equal(VideoUploadStatus.Completed, stored.Status);
        }
    }

    [Fact]
    public async Task Concurrent_Complete_Requests_Complete_Storage_Only_Once()
    {
        await using var baseFactory = new AuthApiFactory();
        var storage = new InMemoryMediaStorage();
        await using var factory = WithStorage(baseFactory, storage);
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "uploadconcurrentcomplete");
        var categoryId = await AddCategoryAsync(factory);
        var session = await CreateUploadSessionAsync(factory, client, owner.AccessToken, categoryId, FileSizeTwoParts);
        storage.AddPart(session.StorageUploadId, 1, PartSize);
        storage.AddPart(session.StorageUploadId, 2, 1000);

        storage.CompleteGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var firstTask = SendAuthorizedAsync(client, HttpMethod.Post, $"/api/videos/uploads/{session.Id}/complete", owner.AccessToken);
        await storage.CompleteStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));

        // Вторая попытка видит Completing, объект ещё не создан и S3 Complete не запускается повторно.
        var secondResponse = await SendAuthorizedAsync(client, HttpMethod.Post, $"/api/videos/uploads/{session.Id}/complete", owner.AccessToken);
        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);

        storage.CompleteGate.TrySetResult();
        var firstResponse = await firstTask.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        Assert.Equal(1, storage.CompleteCalls);
        Assert.Single(storage.CompletedKeys);
    }

    [Fact]
    public async Task Concurrent_Cancel_Requests_Are_Idempotent()
    {
        await using var baseFactory = new AuthApiFactory();
        var storage = new InMemoryMediaStorage();
        await using var factory = WithStorage(baseFactory, storage);
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "uploadconcurrentcancel");
        var categoryId = await AddCategoryAsync(factory);
        var session = await CreateUploadSessionAsync(factory, client, owner.AccessToken, categoryId, FileSizeTwoParts);

        var first = SendAuthorizedAsync(client, HttpMethod.Delete, $"/api/videos/uploads/{session.Id}", owner.AccessToken);
        var second = SendAuthorizedAsync(client, HttpMethod.Delete, $"/api/videos/uploads/{session.Id}", owner.AccessToken);
        var responses = await Task.WhenAll(first, second).WaitAsync(TimeSpan.FromSeconds(10));

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        Assert.Contains(session.StorageUploadId, storage.AbortedUploadIds);
        Assert.Empty(storage.CompletedKeys);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var stored = await db.VideoUploadSessions.SingleAsync(s => s.Id == session.Id);
            Assert.Equal(VideoUploadStatus.Cancelled, stored.Status);
        }
    }

    private sealed record CreatedSession(Guid Id, Guid VideoId, string StorageUploadId, string StorageKey);

    private static WebApplicationFactory<Program> WithStorage(
        AuthApiFactory baseFactory,
        IMediaStorage storage,
        SaveChangesInterceptor? interceptor = null)
    {
        return baseFactory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IMediaStorage>();
                services.AddSingleton(storage);

                if (interceptor != null)
                {
                    services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
                    services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
                    services.RemoveAll<ApplicationDbContext>();
                    services.AddDbContext<ApplicationDbContext>(options =>
                        options.UseInMemoryDatabase(baseFactory.DatabaseName).AddInterceptors(interceptor));
                }
            });
        });
    }

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            HandleCookies = false
        });

    private static async Task<(string AccessToken, Guid UserId)> RegisterAsync(HttpClient client, string userName)
    {
        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            userName,
            email = $"{userName}@example.com",
            password = Password
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);

        return (
            body.GetProperty("accessToken").GetString()!,
            body.GetProperty("user").GetProperty("id").GetGuid());
    }

    private static async Task<Guid> AddCategoryAsync(WebApplicationFactory<Program> factory)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var categoryId = Guid.NewGuid();
        db.Categories.Add(new Category { Id = categoryId, Name = "Upload category" });
        await db.SaveChangesAsync();
        return categoryId;
    }

    private static async Task<CreatedSession> CreateUploadSessionAsync(
        WebApplicationFactory<Program> factory,
        HttpClient client,
        string accessToken,
        Guid categoryId,
        long fileSize)
    {
        var response = await CreateUploadAsync(client, accessToken, categoryId, fileSize);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        var id = body.GetProperty("id").GetGuid();
        var videoId = body.GetProperty("videoId").GetGuid();

        // Внутренние идентификаторы хранилища в API не раскрываются, берём их из БД.
        var session = await GetSessionAsync(factory, id);
        return new CreatedSession(id, videoId, session.StorageUploadId, session.StorageKey);
    }

    private static async Task<VideoUploadSession> GetSessionAsync(WebApplicationFactory<Program> factory, Guid sessionId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.VideoUploadSessions.AsNoTracking().SingleAsync(s => s.Id == sessionId);
    }

    private static Task<HttpResponseMessage> CreateUploadAsync(
        HttpClient client,
        string accessToken,
        Guid categoryId,
        long fileSize,
        string fileName = "movie.mp4",
        string contentType = "video/mp4",
        string? title = null) =>
        SendJsonAsync(client, HttpMethod.Post, "/api/videos/uploads", accessToken, new
        {
            title,
            categoryId,
            fileName,
            contentType,
            fileSize
        });

    private static async Task ExpireSessionAsync(WebApplicationFactory<Program> factory, Guid sessionId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var session = await db.VideoUploadSessions.SingleAsync(s => s.Id == sessionId);
        session.ExpiresAt = DateTime.UtcNow.AddMinutes(-1);
        await db.SaveChangesAsync();
    }

    private static Task<HttpResponseMessage> SendAuthorizedAsync(
        HttpClient client,
        HttpMethod method,
        string url,
        string accessToken)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client.SendAsync(request);
    }

    private static Task<HttpResponseMessage> SendJsonAsync(
        HttpClient client,
        HttpMethod method,
        string url,
        string accessToken,
        object payload)
    {
        var request = new HttpRequestMessage(method, url)
        {
            Content = JsonContent.Create(payload)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client.SendAsync(request);
    }

    private sealed class FailProcessingJobSaveInterceptor : SaveChangesInterceptor
    {
        public bool Enabled { get; set; } = true;
        public int Failures { get; private set; }

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            Check(eventData);
            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }

        public override InterceptionResult<int> SavingChanges(
            DbContextEventData eventData,
            InterceptionResult<int> result)
        {
            Check(eventData);
            return base.SavingChanges(eventData, result);
        }

        private void Check(DbContextEventData eventData)
        {
            if (!Enabled || eventData.Context == null)
            {
                return;
            }

            var addsJob = eventData.Context.ChangeTracker
                .Entries<VideoProcessingJob>()
                .Any(entry => entry.State == EntityState.Added);
            if (addsJob)
            {
                Enabled = false;
                Failures++;
                throw new DbUpdateException("Simulated database failure while saving processing job.");
            }
        }
    }

    private sealed class FailCompletedSessionSaveInterceptor : SaveChangesInterceptor
    {
        public bool Enabled { get; set; } = true;
        public int Failures { get; private set; }

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            Check(eventData);
            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }

        public override InterceptionResult<int> SavingChanges(
            DbContextEventData eventData,
            InterceptionResult<int> result)
        {
            Check(eventData);
            return base.SavingChanges(eventData, result);
        }

        private void Check(DbContextEventData eventData)
        {
            if (!Enabled || eventData.Context == null)
            {
                return;
            }

            foreach (var entry in eventData.Context.ChangeTracker.Entries<VideoUploadSession>())
            {
                if (entry.State == EntityState.Modified && entry.Entity.Status == VideoUploadStatus.Completed)
                {
                    Enabled = false;
                    Failures++;
                    throw new DbUpdateException("Simulated database failure after storage complete.");
                }
            }
        }
    }
}
