using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Backend.Tests;

public class VideoFeedFlowTests
{
    private const string Password = "StrongPassword123456";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task Feed_ReturnsCursorPages_Cards_AndRespectsPrivacy()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

        var owner = await RegisterAsync(client, "feedowner");
        var viewer = await RegisterAsync(client, "feedviewer");
        var hiddenAuthor = await RegisterAsync(client, "feedhidden");

        var categoryId = await AddCategoryAsync(factory, "Feed category");
        var baseTime = new DateTime(2026, 12, 18, 12, 0, 0, DateTimeKind.Utc);
        var oldest = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId,
            title: "Oldest", createdAt: baseTime.AddMinutes(-50));
        var second = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId,
            title: "Second", createdAt: baseTime.AddMinutes(-40));
        var third = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId,
            title: "Third", createdAt: baseTime.AddMinutes(-30));
        var fourth = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId,
            title: "Fourth", createdAt: baseTime.AddMinutes(-20));
        var newest = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId,
            title: "Newest", description: "Newest description", thumbnailUrl: "https://example.com/thumb.jpg",
            createdAt: baseTime.AddMinutes(-10), durationSeconds: 321);
        var hiddenVideo = await TestVideoSeeder.SeedVideoAsync(factory, hiddenAuthor.UserId, categoryId,
            title: "Hidden author video", createdAt: baseTime.AddMinutes(-5));
        await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId,
            title: "Unlisted", visibility: VideoVisibility.Unlisted, createdAt: baseTime.AddMinutes(-4));
        await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId,
            title: "Private", visibility: VideoVisibility.Private, createdAt: baseTime.AddMinutes(-3));
        await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId,
            title: "Processing", status: VideoStatus.Processing, createdAt: baseTime.AddMinutes(-2));

        await SetPublishedAtNullAsync(factory, second);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.VideoReactions.Add(new VideoReaction
            {
                Id = Guid.NewGuid(),
                VideoId = newest,
                UserId = viewer.UserId,
                IsLike = true,
                CreatedAt = DateTime.UtcNow
            });
            db.VideoReactions.Add(new VideoReaction
            {
                Id = Guid.NewGuid(),
                VideoId = newest,
                UserId = owner.UserId,
                IsLike = false,
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }

        var hideResponse = await SendAuthorizedJsonAsync(client, HttpMethod.Put, "/api/users/me/privacy",
            hiddenAuthor.AccessToken, new { isProfilePublic = false });
        Assert.Equal(HttpStatusCode.OK, hideResponse.StatusCode);

        var firstPage = await GetFeedAsync(client, viewer.AccessToken, "?limit=2");
        var firstItems = firstPage.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(2, firstItems.Count);
        Assert.True(firstPage.GetProperty("hasMore").GetBoolean());
        Assert.False(string.IsNullOrWhiteSpace(firstPage.GetProperty("nextCursor").GetString()));
        var feedSessionId = firstPage.GetProperty("feedSessionId").GetGuid();
        Assert.NotEqual(Guid.Empty, feedSessionId);

        Assert.Equal(newest, firstItems[0].GetProperty("video").GetProperty("videoId").GetGuid());
        Assert.Equal(fourth, firstItems[1].GetProperty("video").GetProperty("videoId").GetGuid());
        Assert.Equal(0, firstItems[0].GetProperty("position").GetInt32());
        Assert.Equal(1, firstItems[1].GetProperty("position").GetInt32());

        var card = firstItems[0].GetProperty("video");
        Assert.Equal("Newest", card.GetProperty("title").GetString());
        Assert.Equal("Newest description", card.GetProperty("description").GetString());
        Assert.Equal("https://example.com/thumb.jpg", card.GetProperty("thumbnailUrl").GetString());
        Assert.Equal(321, card.GetProperty("durationSeconds").GetInt32());
        Assert.Equal("Video", card.GetProperty("contentType").GetString());
        Assert.Equal(baseTime.AddMinutes(-10), card.GetProperty("publishedAt").GetDateTime());
        Assert.Equal(0, card.GetProperty("viewsCount").GetInt64());
        Assert.Equal(1, card.GetProperty("likesCount").GetInt32());
        Assert.Equal(1, card.GetProperty("dislikesCount").GetInt32());
        Assert.Equal(categoryId, card.GetProperty("categoryId").GetGuid());
        Assert.Equal("Feed category", card.GetProperty("categoryName").GetString());
        Assert.NotEqual(Guid.Empty, card.GetProperty("channelId").GetGuid());
        Assert.Equal("feedowner", card.GetProperty("channelName").GetString());
        Assert.Equal("feedowner", card.GetProperty("channelSlug").GetString());
        Assert.Equal(owner.UserId, card.GetProperty("authorId").GetGuid());
        Assert.Equal("feedowner", card.GetProperty("authorName").GetString());
        Assert.True(card.TryGetProperty("channelAvatarUrl", out _));
        Assert.True(card.TryGetProperty("authorAvatarUrl", out _));
        Assert.False(card.TryGetProperty("videoUrl", out _));
        Assert.False(card.TryGetProperty("originalFileKey", out _));
        Assert.False(card.TryGetProperty("customThumbnailKey", out _));
        Assert.False(card.TryGetProperty("visibility", out _));
        Assert.False(card.TryGetProperty("status", out _));

        var secondPage = await GetFeedAsync(client, viewer.AccessToken,
            $"?limit=2&feedSessionId={feedSessionId}&cursor={Uri.EscapeDataString(firstPage.GetProperty("nextCursor").GetString()!)}");
        Assert.Equal(feedSessionId, secondPage.GetProperty("feedSessionId").GetGuid());
        var secondItems = secondPage.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(2, secondItems.Count);
        Assert.Equal(third, secondItems[0].GetProperty("video").GetProperty("videoId").GetGuid());
        Assert.Equal(second, secondItems[1].GetProperty("video").GetProperty("videoId").GetGuid());
        Assert.Equal(2, secondItems[0].GetProperty("position").GetInt32());
        Assert.Equal(3, secondItems[1].GetProperty("position").GetInt32());
        Assert.True(secondPage.GetProperty("hasMore").GetBoolean());
        Assert.Equal(baseTime.AddMinutes(-40),
            secondItems[1].GetProperty("video").GetProperty("publishedAt").GetDateTime());

        var thirdPage = await GetFeedAsync(client, viewer.AccessToken,
            $"?limit=2&feedSessionId={feedSessionId}&cursor={Uri.EscapeDataString(secondPage.GetProperty("nextCursor").GetString()!)}");
        Assert.Equal(feedSessionId, thirdPage.GetProperty("feedSessionId").GetGuid());
        var thirdItems = thirdPage.GetProperty("items").EnumerateArray().ToList();
        Assert.Single(thirdItems);
        Assert.Equal(oldest, thirdItems[0].GetProperty("video").GetProperty("videoId").GetGuid());
        Assert.Equal(4, thirdItems[0].GetProperty("position").GetInt32());
        Assert.False(thirdPage.GetProperty("hasMore").GetBoolean());
        Assert.Equal(JsonValueKind.Null, thirdPage.GetProperty("nextCursor").ValueKind);

        var allIds = firstItems.Concat(secondItems).Concat(thirdItems)
            .Select(item => item.GetProperty("video").GetProperty("videoId").GetGuid())
            .ToList();
        Assert.Equal(5, allIds.Distinct().Count());
        Assert.DoesNotContain(hiddenVideo, allIds);

        var anonymousFeed = await GetFeedAsync(client, null, "?limit=50");
        var anonymousIds = anonymousFeed.GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("video").GetProperty("videoId").GetGuid())
            .ToList();
        Assert.DoesNotContain(hiddenVideo, anonymousIds);

        var hiddenOwnerFeed = await GetFeedAsync(client, hiddenAuthor.AccessToken, "?limit=50");
        var hiddenOwnerIds = hiddenOwnerFeed.GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("video").GetProperty("videoId").GetGuid())
            .ToList();
        Assert.Contains(hiddenVideo, hiddenOwnerIds);

        var repeatedPage = await GetFeedAsync(client, viewer.AccessToken,
            $"?limit=2&feedSessionId={feedSessionId}&cursor={Uri.EscapeDataString(firstPage.GetProperty("nextCursor").GetString()!)}");
        var repeatedPositions = repeatedPage.GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("position").GetInt32())
            .ToList();
        Assert.Equal(new[] { 2, 3 }, repeatedPositions);

        var invalidCursor = await SendAuthorizedAsync(client, HttpMethod.Get, "/api/videos?cursor=not-a-cursor",
            viewer.AccessToken);
        Assert.Equal(HttpStatusCode.BadRequest, invalidCursor.StatusCode);

        var invalidSource = await SendAuthorizedAsync(client, HttpMethod.Get, "/api/videos?source=Unknown",
            viewer.AccessToken);
        Assert.Equal(HttpStatusCode.BadRequest, invalidSource.StatusCode);

        var searchFeed = await GetFeedAsync(client, viewer.AccessToken, "?limit=5&source=Search");
        Assert.Equal(HttpStatusCode.OK, (await SendAuthorizedAsync(client, HttpMethod.Get,
            "/api/videos?limit=1000", viewer.AccessToken)).StatusCode);
        Assert.NotEqual(feedSessionId, searchFeed.GetProperty("feedSessionId").GetGuid());
    }

    [Fact]
    public void FeedCursorQuery_TranslatesToNpgsql()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql("Host=localhost;Database=unused;Username=unused;Password=unused")
            .Options;
        using var db = new ApplicationDbContext(options);
        var afterPublishedAt = new DateTime(2026, 12, 18, 12, 0, 0, DateTimeKind.Utc);
        var afterVideoId = Guid.NewGuid();

        var sql = db.Videos
            .AsNoTracking()
            .Where(video => video.Status == VideoStatus.Ready && video.Visibility == VideoVisibility.Public)
            .Where(video =>
                (video.PublishedAt ?? video.CreatedAt) < afterPublishedAt ||
                ((video.PublishedAt ?? video.CreatedAt) == afterPublishedAt &&
                 video.Id.CompareTo(afterVideoId) < 0))
            .OrderByDescending(video => video.PublishedAt ?? video.CreatedAt)
            .ThenByDescending(video => video.Id)
            .Take(21)
            .Select(video => new { video.Id })
            .ToQueryString();

        Assert.Contains("COALESCE", sql);
        Assert.Contains("ORDER BY", sql);
    }

    [Fact]
    public void FeedSessionItemPosition_IsUniqueWithinSession()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql("Host=localhost;Database=unused;Username=unused;Password=unused")
            .Options;
        using var db = new ApplicationDbContext(options);
        var entity = db.Model.FindEntityType(typeof(FeedSessionItem));
        Assert.NotNull(entity);

        var index = entity!.GetIndexes().Single(item =>
            item.Properties.Select(property => property.Name)
                .SequenceEqual(new[] { "FeedSessionId", "Position" }));
        Assert.True(index.IsUnique);
    }

    private static async Task<JsonElement> GetFeedAsync(HttpClient client, string? accessToken, string query)
    {
        var response = await SendAuthorizedAsync(client, HttpMethod.Get, $"/api/videos{query}", accessToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
    }

    private static async Task<Guid> AddCategoryAsync(AuthApiFactory factory, string name)
    {
        var categoryId = Guid.NewGuid();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.Categories.Add(new Category { Id = categoryId, Name = name });
        await db.SaveChangesAsync();
        return categoryId;
    }

    private static async Task SetPublishedAtNullAsync(AuthApiFactory factory, Guid videoId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var video = await db.Videos.SingleAsync(item => item.Id == videoId);
        video.PublishedAt = null;
        await db.SaveChangesAsync();
    }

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

    private static Task<HttpResponseMessage> SendAuthorizedAsync(
        HttpClient client,
        HttpMethod method,
        string path,
        string? accessToken)
    {
        var request = new HttpRequestMessage(method, path);
        if (!string.IsNullOrEmpty(accessToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        return client.SendAsync(request);
    }

    private static Task<HttpResponseMessage> SendAuthorizedJsonAsync(
        HttpClient client,
        HttpMethod method,
        string path,
        string? accessToken,
        object payload)
    {
        var request = new HttpRequestMessage(method, path)
        {
            Content = JsonContent.Create(payload)
        };
        if (!string.IsNullOrEmpty(accessToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        return client.SendAsync(request);
    }
}
