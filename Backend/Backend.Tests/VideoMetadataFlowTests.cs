using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Backend.Application.Interfaces;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using Xunit;

namespace Backend.Tests;

public partial class VideoUploadFlowTests
{
    [Fact]
    public async Task Visibility_Changes_Access_And_Preserves_Existing_Value_If_Omitted()
    {
        await using var baseFactory = new AuthApiFactory();
        var storage = new InMemoryMediaStorage();
        await using var factory = WithStorage(baseFactory, storage);
        using var client = CreateClient(factory);
        var owner = await RegisterAsync(client, "visibilityowner");
        var category = await AddCategoryAsync(factory);
        var newCategory = await AddCategoryAsync(factory);

        object CreatePayload(object visibility) => new
        {
            categoryId = category, fileName = "video.mp4", contentType = "video/mp4",
            fileSize = 250, visibility
        };

        using var invalid = await SendJsonAsync(client, HttpMethod.Post, "/api/videos/uploads", owner.AccessToken, CreatePayload(42));
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal(0, storage.InitiateCalls);

        using var created = await SendJsonAsync(client, HttpMethod.Post, "/api/videos/uploads", owner.AccessToken, CreatePayload("Public"));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var draft = await created.Content.ReadFromJsonAsync<JsonElement>();
        var videoId = draft.GetProperty("videoId").GetGuid();
        var publicPath = $"/api/videos/{videoId}";
        var editPath = $"/api/videos/my/{videoId}";
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(publicPath)).StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var video = await db.Videos.SingleAsync(item => item.Id == videoId);
            Assert.Equal(VideoVisibility.Public, video.Visibility);
            // Processing is outside the thumbnail and visibility workflows.
            video.Status = VideoStatus.Ready;
            await db.SaveChangesAsync();
        }

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(publicPath)).StatusCode);
        Assert.Contains(await GetFeedItemsAsync(client), item => item.GetProperty("videoId").GetGuid() == videoId);

        async Task<HttpResponseMessage> Edit(object payload) =>
            await SendJsonAsync(client, HttpMethod.Put, editPath, owner.AccessToken, payload);

        using var missingCategory = await Edit(new { title = "Video", categoryId = Guid.NewGuid(), visibility = "Private" });
        Assert.Equal(HttpStatusCode.BadRequest, missingCategory.StatusCode);

        using var unlisted = await Edit(new { title = "Video", categoryId = newCategory, visibility = "Unlisted" });
        Assert.Equal(HttpStatusCode.OK, unlisted.StatusCode);
        var update = await unlisted.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Unlisted", update.GetProperty("visibility").GetString());
        Assert.Equal(newCategory, update.GetProperty("categoryId").GetGuid());
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(publicPath)).StatusCode);
        Assert.DoesNotContain(await GetFeedItemsAsync(client), item => item.GetProperty("videoId").GetGuid() == videoId);

        using var titleOnly = await Edit(new { title = "Renamed", categoryId = newCategory });
        var unchanged = await titleOnly.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Unlisted", unchanged.GetProperty("visibility").GetString());

        using var makePrivate = await Edit(new { title = "Renamed", categoryId = newCategory, visibility = "Private" });
        Assert.Equal(HttpStatusCode.OK, makePrivate.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(publicPath)).StatusCode);
        using var ownerView = await SendAuthorizedAsync(client, HttpMethod.Get, publicPath, owner.AccessToken);
        Assert.Equal(HttpStatusCode.OK, ownerView.StatusCode);
    }

    [Fact]
    public async Task Cover_Requires_Owner_And_Preserves_Existing_Image_Until_Replacement_Is_Saved()
    {
        await using var baseFactory = new AuthApiFactory();
        var storage = new InMemoryMediaStorage();
        await using var factory = WithStorage(baseFactory, storage);
        using var client = CreateClient(factory);
        var owner = await RegisterAsync(client, "thumbnailowner");
        var viewer = await RegisterAsync(client, "thumbnailviewer");
        var category = await AddCategoryAsync(factory);
        var videoId = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, category, visibility: VideoVisibility.Private);
        var generatedKey = $"videos/{videoId}/thumbnail/generated.png";
        var generated = CreateCover(new Rgba32(12, 34, 56));
        using (var stream = new MemoryStream(generated))
        {
            await storage.SaveAsync(generatedKey, stream, "image/png");
        }

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var video = await db.Videos.SingleAsync(item => item.Id == videoId);
            video.GeneratedThumbnailKey = generatedKey;
            await db.SaveChangesAsync();
        }

        var editPath = $"/api/videos/my/{videoId}/thumbnail";
        var imagePath = $"/api/videos/{videoId}/thumbnail";

        async Task<HttpResponseMessage> Upload(string token, byte[] bytes)
        {
            using var body = new MultipartFormDataContent();
            var content = new ByteArrayContent(bytes);
            content.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
            body.Add(content, "file", "cover.jpg");
            using var request = new HttpRequestMessage(HttpMethod.Post, editPath) { Content = body };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return await client.SendAsync(request);
        }

        async Task<string?> CurrentCustomKey()
        {
            using var scope = factory.Services.CreateScope();
            return await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Videos
                .Where(video => video.Id == videoId).Select(video => video.CustomThumbnailKey).SingleAsync();
        }

        async Task<byte[]> ReadCover()
        {
            using var response = await SendAuthorizedAsync(client, HttpMethod.Get, imagePath, owner.AccessToken);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.True(response.Headers.CacheControl?.NoStore);
            Assert.Equal("image/png", response.Content.Headers.ContentType?.MediaType);
            return await response.Content.ReadAsByteArrayAsync();
        }

        var first = CreateCover(new Rgba32(100, 40, 12));
        var second = CreateCover(new Rgba32(20, 120, 60));
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(imagePath)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedAsync(client, HttpMethod.Get, imagePath, viewer.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Upload(viewer.AccessToken, first)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedAsync(client, HttpMethod.Delete, editPath, viewer.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Upload(owner.AccessToken, first[..8])).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Upload(owner.AccessToken, new byte[3 * 1024 * 1024 + 1])).StatusCode);

        using var uploaded = await Upload(owner.AccessToken, first);
        Assert.Equal(HttpStatusCode.OK, uploaded.StatusCode);
        var coverData = await uploaded.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(coverData.GetProperty("hasCustomThumbnail").GetBoolean());
        Assert.Equal(imagePath, coverData.GetProperty("thumbnailUrl").GetString());
        var firstKey = await CurrentCustomKey();
        Assert.NotNull(firstKey);
        var before = await ReadCover();

        storage.SaveError = new MediaStorageException("storage unavailable");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await Upload(owner.AccessToken, second)).StatusCode);
        storage.SaveError = null;
        Assert.Equal(firstKey, await CurrentCustomKey());
        Assert.Equal(before, await ReadCover());

        using var replaced = await Upload(owner.AccessToken, second);
        Assert.Equal(HttpStatusCode.OK, replaced.StatusCode);
        var secondKey = await CurrentCustomKey();
        Assert.NotNull(secondKey);
        Assert.NotEqual(firstKey, secondKey);
        Assert.False(await storage.ExistsAsync(firstKey));
        Assert.True(await storage.ExistsAsync(secondKey));
        Assert.False(before.SequenceEqual(await ReadCover()));

        using var deleted = await SendAuthorizedAsync(client, HttpMethod.Delete, editPath, owner.AccessToken);
        Assert.Equal(HttpStatusCode.OK, deleted.StatusCode);
        var after = await deleted.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(after.GetProperty("hasCustomThumbnail").GetBoolean());
        Assert.Equal(imagePath, after.GetProperty("thumbnailUrl").GetString());
        Assert.False(await storage.ExistsAsync(secondKey));
        Assert.True(await storage.ExistsAsync(generatedKey));
        Assert.Equal(generated, await ReadCover());
    }

    private static async Task<List<JsonElement>> GetFeedItemsAsync(HttpClient client)
    {
        var feed = await client.GetFromJsonAsync<JsonElement>("/api/videos");
        if (!feed.TryGetProperty("items", out var items))
        {
            return new List<JsonElement>();
        }

        return items.EnumerateArray()
            .Select(item => item.GetProperty("video").Clone())
            .ToList();
    }

    private static byte[] CreateCover(Rgba32 color)
    {
        using var image = new Image<Rgba32>(8, 8, color);
        using var stream = new MemoryStream();
        image.SaveAsPng(stream);
        return stream.ToArray();
    }
}
