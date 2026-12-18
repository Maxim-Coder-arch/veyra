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

public class FeedImpressionsFlowTests
{
    private const string Password = "StrongPassword123456";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task Impressions_AcceptOnlyIssuedFeedItems_AreIdempotent_AndUseAuthUser()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

        var owner = await RegisterAsync(client, "impressionowner");
        var viewer = await RegisterAsync(client, "impressionviewer");
        var categoryId = await AddCategoryAsync(factory);
        var baseTime = new DateTime(2026, 12, 18, 12, 0, 0, DateTimeKind.Utc);
        var video0 = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId,
            title: "Impression 0", createdAt: baseTime.AddMinutes(-1));
        var video1 = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId,
            title: "Impression 1", createdAt: baseTime.AddMinutes(-2));
        var video2 = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId,
            title: "Impression 2", createdAt: baseTime.AddMinutes(-3));
        await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId,
            title: "Impression 3", createdAt: baseTime.AddMinutes(-4));

        var feed = await GetFeedAsync(client, viewer.AccessToken, "?limit=3&source=Search");
        var feedSessionId = feed.GetProperty("feedSessionId").GetGuid();
        var items = feed.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(3, items.Count);
        Assert.Equal(video0, items[0].GetProperty("video").GetProperty("videoId").GetGuid());
        Assert.Equal(video1, items[1].GetProperty("video").GetProperty("videoId").GetGuid());
        Assert.Equal(video2, items[2].GetProperty("video").GetProperty("videoId").GetGuid());
        Assert.Equal(0, items[0].GetProperty("position").GetInt32());
        Assert.Equal(2, items[2].GetProperty("position").GetInt32());

        var accepted = await SendImpressionsAsync(client, viewer.AccessToken, feedSessionId, new[]
        {
            new { videoId = video0, position = 0 },
            new { videoId = video2, position = 2 }
        });
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
        var acceptedBody = await accepted.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal(2, acceptedBody.GetProperty("acceptedCount").GetInt32());
        Assert.Equal(0, acceptedBody.GetProperty("ignoredCount").GetInt32());

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var impressions = await db.FeedImpressions
                .Where(item => item.FeedSessionId == feedSessionId)
                .OrderBy(item => item.Position)
                .ToListAsync();
            Assert.Equal(2, impressions.Count);
            Assert.All(impressions, impression =>
            {
                Assert.Equal(viewer.UserId, impression.UserId);
                Assert.Equal(VideoViewSource.Search, impression.Source);
            });
            Assert.Equal(new[] { 0, 2 }, impressions.Select(item => item.Position).ToArray());

            var issued = await db.FeedSessionItems
                .Where(item => item.FeedSessionId == feedSessionId)
                .OrderBy(item => item.Position)
                .Select(item => item.VideoId)
                .ToListAsync();
            Assert.Equal(new[] { video0, video1, video2 }, issued.ToArray());
        }

        var repeated = await SendImpressionsAsync(client, viewer.AccessToken, feedSessionId, new[]
        {
            new { videoId = video0, position = 0 },
            new { videoId = video2, position = 2 }
        });
        var repeatedBody = await repeated.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal(0, repeatedBody.GetProperty("acceptedCount").GetInt32());
        Assert.Equal(2, repeatedBody.GetProperty("ignoredCount").GetInt32());
        Assert.Equal(2, await CountImpressionsAsync(factory, feedSessionId));

        var forged = await SendImpressionsAsync(client, viewer.AccessToken, feedSessionId, new[]
        {
            new { videoId = video1, position = 5 },
            new { videoId = Guid.NewGuid(), position = 0 },
            new { videoId = video0, position = 1 }
        });
        var forgedBody = await forged.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal(0, forgedBody.GetProperty("acceptedCount").GetInt32());
        Assert.Equal(3, forgedBody.GetProperty("ignoredCount").GetInt32());
        Assert.Equal(2, await CountImpressionsAsync(factory, feedSessionId));

        var duplicated = await SendImpressionsAsync(client, viewer.AccessToken, feedSessionId, new[]
        {
            new { videoId = video1, position = 1 },
            new { videoId = video1, position = 1 }
        });
        var duplicatedBody = await duplicated.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal(1, duplicatedBody.GetProperty("acceptedCount").GetInt32());
        Assert.Equal(1, duplicatedBody.GetProperty("ignoredCount").GetInt32());
        Assert.Equal(3, await CountImpressionsAsync(factory, feedSessionId));

        Assert.Equal(HttpStatusCode.NotFound,
            (await SendImpressionsAsync(client, owner.AccessToken, feedSessionId,
                new[] { new { videoId = video1, position = 1 } })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await SendImpressionsAsync(client, null, feedSessionId,
                new[] { new { videoId = video1, position = 1 } })).StatusCode);

        var anonymousFeed = await GetFeedAsync(client, null, "?limit=2");
        var anonymousSessionId = anonymousFeed.GetProperty("feedSessionId").GetGuid();
        var anonymousItems = anonymousFeed.GetProperty("items").EnumerateArray().ToList();
        var anonymousFirstVideo = anonymousItems[0].GetProperty("video").GetProperty("videoId").GetGuid();
        var anonymousSecondVideo = anonymousItems[1].GetProperty("video").GetProperty("videoId").GetGuid();

        var anonymousAccepted = await SendImpressionsAsync(client, null, anonymousSessionId, new[]
        {
            new { videoId = anonymousFirstVideo, position = 0 }
        });
        Assert.Equal(HttpStatusCode.OK, anonymousAccepted.StatusCode);

        var authenticatedOnAnonymousSession = await SendImpressionsAsync(client, viewer.AccessToken, anonymousSessionId, new[]
        {
            new { videoId = anonymousSecondVideo, position = 1 }
        });
        Assert.Equal(HttpStatusCode.OK, authenticatedOnAnonymousSession.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var impressions = await db.FeedImpressions
                .Where(item => item.FeedSessionId == anonymousSessionId)
                .OrderBy(item => item.Position)
                .ToListAsync();
            Assert.Equal(2, impressions.Count);
            Assert.Null(impressions[0].UserId);
            Assert.Equal(VideoViewSource.Feed, impressions[0].Source);
            Assert.Equal(viewer.UserId, impressions[1].UserId);
        }
    }

    [Fact]
    public async Task Impressions_RejectInvalidBatch_AndExpiredSession()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

        var owner = await RegisterAsync(client, "impressioninvalid");
        var categoryId = await AddCategoryAsync(factory);
        await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId, title: "Invalid 0");

        var feed = await GetFeedAsync(client, null, "?limit=5");
        var feedSessionId = feed.GetProperty("feedSessionId").GetGuid();
        var videoId = feed.GetProperty("items").EnumerateArray().First()
            .GetProperty("video").GetProperty("videoId").GetGuid();

        Assert.Equal(HttpStatusCode.BadRequest,
            (await SendImpressionsAsync(client, null, Guid.Empty, new[] { new { videoId, position = 0 } })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await SendImpressionsAsync(client, null, feedSessionId, Array.Empty<object>())).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await SendImpressionsAsync(client, null, feedSessionId, new[] { new { videoId = Guid.Empty, position = 0 } })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await SendImpressionsAsync(client, null, feedSessionId, new[] { new { videoId, position = -1 } })).StatusCode);

        var oversized = Enumerable.Range(0, 101)
            .Select(index => new { videoId, position = index })
            .ToArray();
        Assert.Equal(HttpStatusCode.BadRequest,
            (await SendImpressionsAsync(client, null, feedSessionId, oversized)).StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var session = await db.FeedSessions.SingleAsync(item => item.Id == feedSessionId);
            session.ExpiresAt = DateTime.UtcNow.AddMinutes(-1);
            await db.SaveChangesAsync();
        }

        Assert.Equal(HttpStatusCode.NotFound,
            (await SendImpressionsAsync(client, null, feedSessionId, new[] { new { videoId, position = 0 } })).StatusCode);
    }

    [Fact]
    public async Task Clicks_AreRecordedOncePerImpression_AndValidated()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

        var owner = await RegisterAsync(client, "clickowner");
        var viewer = await RegisterAsync(client, "clickviewer");
        var categoryId = await AddCategoryAsync(factory);
        var baseTime = new DateTime(2026, 12, 18, 12, 0, 0, DateTimeKind.Utc);
        var video0 = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId,
            title: "Click 0", createdAt: baseTime.AddMinutes(-1));
        var video1 = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId,
            title: "Click 1", createdAt: baseTime.AddMinutes(-2));

        var feed = await GetFeedAsync(client, viewer.AccessToken, "?limit=2");
        var feedSessionId = feed.GetProperty("feedSessionId").GetGuid();
        var items = feed.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(video0, items[0].GetProperty("video").GetProperty("videoId").GetGuid());
        Assert.Equal(video1, items[1].GetProperty("video").GetProperty("videoId").GetGuid());

        Assert.Equal(HttpStatusCode.NotFound,
            (await SendClickAsync(client, viewer.AccessToken, feedSessionId, video0)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await SendClickAsync(client, viewer.AccessToken, Guid.Empty, video0)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await SendClickAsync(client, viewer.AccessToken, feedSessionId, Guid.Empty)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await SendClickAsync(client, viewer.AccessToken, Guid.NewGuid(), video0)).StatusCode);

        var impression = await SendImpressionsAsync(client, viewer.AccessToken, feedSessionId, new[]
        {
            new { videoId = video0, position = 0 }
        });
        Assert.Equal(HttpStatusCode.OK, impression.StatusCode);

        Assert.Equal(HttpStatusCode.NotFound,
            (await SendClickAsync(client, owner.AccessToken, feedSessionId, video0)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await SendClickAsync(client, null, feedSessionId, video0)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await SendClickAsync(client, viewer.AccessToken, feedSessionId, video1)).StatusCode);

        var clicked = await SendClickAsync(client, viewer.AccessToken, feedSessionId, video0);
        Assert.Equal(HttpStatusCode.OK, clicked.StatusCode);
        var clickedBody = await clicked.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.True(clickedBody.GetProperty("recorded").GetBoolean());

        DateTime? firstClickedAt;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var stored = await db.FeedImpressions.SingleAsync(item =>
                item.FeedSessionId == feedSessionId && item.VideoId == video0);
            Assert.NotNull(stored.ClickedAt);
            firstClickedAt = stored.ClickedAt;
        }

        var repeated = await SendClickAsync(client, viewer.AccessToken, feedSessionId, video0);
        Assert.Equal(HttpStatusCode.OK, repeated.StatusCode);
        var repeatedBody = await repeated.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.False(repeatedBody.GetProperty("recorded").GetBoolean());

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var stored = await db.FeedImpressions.SingleAsync(item =>
                item.FeedSessionId == feedSessionId && item.VideoId == video0);
            Assert.Equal(firstClickedAt, stored.ClickedAt);
            Assert.Equal(1, await db.FeedImpressions.CountAsync(item =>
                item.FeedSessionId == feedSessionId && item.ClickedAt != null));
            Assert.Equal(1, await db.FeedImpressions.CountAsync(item => item.FeedSessionId == feedSessionId));
        }

        var anonymousFeed = await GetFeedAsync(client, null, "?limit=1");
        var anonymousSessionId = anonymousFeed.GetProperty("feedSessionId").GetGuid();
        var anonymousVideo = anonymousFeed.GetProperty("items").EnumerateArray().First()
            .GetProperty("video").GetProperty("videoId").GetGuid();
        Assert.Equal(HttpStatusCode.OK,
            (await SendImpressionsAsync(client, null, anonymousSessionId, new[]
            {
                new { videoId = anonymousVideo, position = 0 }
            })).StatusCode);

        var anonymousClick = await SendClickAsync(client, null, anonymousSessionId, anonymousVideo);
        Assert.Equal(HttpStatusCode.OK, anonymousClick.StatusCode);
        var anonymousBody = await anonymousClick.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.True(anonymousBody.GetProperty("recorded").GetBoolean());

        Assert.Equal(HttpStatusCode.NotFound,
            (await SendClickAsync(client, viewer.AccessToken, anonymousSessionId, anonymousVideo)).StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var session = await db.FeedSessions.SingleAsync(item => item.Id == anonymousSessionId);
            session.ExpiresAt = DateTime.UtcNow.AddMinutes(-1);
            await db.SaveChangesAsync();
        }

        Assert.Equal(HttpStatusCode.NotFound,
            (await SendClickAsync(client, null, anonymousSessionId, anonymousVideo)).StatusCode);
    }

    private static Task<HttpResponseMessage> SendClickAsync(
        HttpClient client,
        string? accessToken,
        Guid feedSessionId,
        Guid videoId)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/feed/clicks")
        {
            Content = JsonContent.Create(new { feedSessionId, videoId })
        };
        if (!string.IsNullOrEmpty(accessToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        return client.SendAsync(request);
    }

    private static async Task<JsonElement> GetFeedAsync(HttpClient client, string? accessToken, string query)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/videos{query}");
        if (!string.IsNullOrEmpty(accessToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
    }

    private static Task<HttpResponseMessage> SendImpressionsAsync(
        HttpClient client,
        string? accessToken,
        Guid feedSessionId,
        object[] items)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/feed/impressions")
        {
            Content = JsonContent.Create(new { feedSessionId, items })
        };
        if (!string.IsNullOrEmpty(accessToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        return client.SendAsync(request);
    }

    private static async Task<int> CountImpressionsAsync(AuthApiFactory factory, Guid feedSessionId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.FeedImpressions.CountAsync(item => item.FeedSessionId == feedSessionId);
    }

    private static async Task<Guid> AddCategoryAsync(AuthApiFactory factory)
    {
        var categoryId = Guid.NewGuid();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.Categories.Add(new Category { Id = categoryId, Name = "Impressions category" });
        await db.SaveChangesAsync();
        return categoryId;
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
}
