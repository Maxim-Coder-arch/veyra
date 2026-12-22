using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Backend.Application.Helpers;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Backend.Tests;

public class VideoStatsFlowTests
{
    private const string Password = "StrongPassword123456";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task Totals_UseViewedAtAndThePersistedCutoffWithoutChangingQualifiedBuckets()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();
        var owner = await RegisterAsync(client, "hourlycutoffowner");
        var category = await AddCategoryAsync(factory);
        var videoId = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, category);
        var now = DateTime.UtcNow;
        var hour = now.Date.AddHours(now.Hour - 3);
        var cutoff = hour.AddMinutes(25);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.VideoStatsCollection.Add(new VideoStatsCollection { TotalViewsStartedAt = cutoff });
            db.VideoViews.AddRange(
                View(hour.AddSeconds(-1)),
                View(cutoff.AddSeconds(-1), hour.AddMinutes(30), 8),
                View(cutoff),
                View(hour.AddMinutes(59), hour.AddHours(1), 100, true),
                View(hour.AddHours(1)),
                View(hour.AddHours(2)));
            await db.SaveChangesAsync();
        }

        for (var pass = 0; pass < 2; pass++)
        {
            using var scope = factory.Services.CreateScope();
            var helper = scope.ServiceProvider.GetRequiredService<VideoStatsHelper>();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            await helper.RecalculateVideoAsync(videoId, hour.AddHours(-1).AddMinutes(40), hour.AddMinutes(39));
            var first = await db.VideoStatsHourly.AsNoTracking().SingleAsync(row => row.HourStart == hour);
            Assert.False(await db.VideoStatsHourly.AnyAsync(row => row.HourStart < hour || row.HourStart >= hour.AddHours(2)));
            Assert.Equal(2, first.TotalViewsCount);
            Assert.Equal(1, first.ViewsCount);
            Assert.Equal(0, first.CompletedViewsCount);
            Assert.Equal(8, first.WatchSecondsTotal);

            await helper.RecalculateVideoAsync(videoId, hour.AddHours(1), hour.AddHours(1).AddMinutes(5));
            var second = await db.VideoStatsHourly.AsNoTracking().SingleAsync(row => row.HourStart == hour.AddHours(1));
            Assert.Equal(1, second.TotalViewsCount);
            Assert.Equal(1, second.ViewsCount);
            Assert.Equal(1, second.CompletedViewsCount);
            Assert.Equal(100, second.WatchSecondsTotal);
            Assert.Equal(2, await db.VideoStatsHourly.CountAsync());
            Assert.Equal(2, (await db.Videos.AsNoTracking().SingleAsync(video => video.Id == videoId)).ViewsCount);
        }

        await RecalculateAsync(factory);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var rows = await db.VideoStatsHourly.OrderBy(row => row.HourStart).ToListAsync();
            Assert.Equal(new[] { 2, 1, 1 }, rows.Select(row => row.TotalViewsCount));
            Assert.Equal(cutoff, (await db.VideoStatsCollection.SingleAsync()).TotalViewsStartedAt);
        }

        VideoView View(DateTime viewedAt, DateTime? qualifiedAt = null, int watched = 0, bool completed = false) => new()
        {
            Id = Guid.NewGuid(),
            VideoId = videoId,
            ViewedAt = viewedAt,
            QualifiedAt = qualifiedAt,
            IsQualified = qualifiedAt.HasValue,
            IsCompleted = completed,
            WatchedSeconds = watched
        };
    }

    [Fact]
    public async Task TotalOnlyBucket_DoesNotChangePublishedQualifiedStatistics()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();
        var owner = await RegisterAsync(client, "unqualifiedstatowner");
        var category = await AddCategoryAsync(factory);
        var videoId = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, category);
        var now = DateTime.UtcNow;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.VideoStatsCollection.Add(new VideoStatsCollection { TotalViewsStartedAt = now.AddHours(-2) });
            db.VideoViews.Add(new VideoView { VideoId = videoId, ViewedAt = now });
            await db.SaveChangesAsync();
        }

        await RecalculateAsync(factory);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            Assert.Equal(1, (await db.VideoStatsHourly.SingleAsync()).TotalViewsCount);
        }

        var stats = await GetStatsAsync(client, owner.AccessToken, videoId);
        Assert.Equal(0, stats.GetProperty("total").GetProperty("viewsCount").GetInt64());
        Assert.Equal(JsonValueKind.Null, stats.GetProperty("total").GetProperty("updatedAt").ValueKind);
    }

    [Fact]
    public async Task Stats_ReturnsTotalsAndIntervals_AfterRecalculation()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

        var owner = await RegisterAsync(client, "statsowner");
        var viewer = await RegisterAsync(client, "statsviewer");
        var viewer2 = await RegisterAsync(client, "statsviewer2");
        var categoryId = await AddCategoryAsync(factory);
        var videoId = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId, durationSeconds: 100);

        await QualifyViewAsync(factory, client, videoId, viewer.AccessToken, 30);
        await QualifyViewAsync(factory, client, videoId, viewer2.AccessToken, 100, complete: true);
        await QualifyViewAsync(factory, client, videoId, null, 30);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.VideoReactions.Add(new VideoReaction
            {
                Id = Guid.NewGuid(),
                VideoId = videoId,
                UserId = viewer.UserId,
                IsLike = true,
                CreatedAt = DateTime.UtcNow
            });
            db.VideoReactions.Add(new VideoReaction
            {
                Id = Guid.NewGuid(),
                VideoId = videoId,
                UserId = viewer2.UserId,
                IsLike = false,
                CreatedAt = DateTime.UtcNow
            });
            db.Comments.Add(new Comment
            {
                Id = Guid.NewGuid(),
                VideoId = videoId,
                AuthorId = viewer.UserId,
                Text = "Stats comment",
                Depth = 0,
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }

        var feed = await GetFeedAsync(client, viewer.AccessToken, "?limit=10");
        var feedSessionId = feed.GetProperty("feedSessionId").GetGuid();
        var feedItem = feed.GetProperty("items").EnumerateArray()
            .Single(item => item.GetProperty("video").GetProperty("videoId").GetGuid() == videoId);
        var position = feedItem.GetProperty("position").GetInt32();
        var impressionResponse = await SendImpressionsAsync(client, viewer.AccessToken, feedSessionId, videoId, position);
        Assert.Equal(HttpStatusCode.OK, impressionResponse.StatusCode);

        var beforeRecalculation = await GetStatsAsync(client, owner.AccessToken, videoId);
        var beforeTotal = beforeRecalculation.GetProperty("total");
        Assert.Equal(3, beforeTotal.GetProperty("viewsCount").GetInt64());
        Assert.Equal(3, beforeTotal.GetProperty("uniqueViewersCount").GetInt32());
        Assert.Equal(1, beforeTotal.GetProperty("likesCount").GetInt32());
        Assert.Equal(1, beforeTotal.GetProperty("dislikesCount").GetInt32());
        Assert.Equal(1, beforeTotal.GetProperty("commentsCount").GetInt32());
        Assert.Equal(1, beforeTotal.GetProperty("impressionsCount").GetInt64());
        Assert.Equal(160d / 3d, beforeTotal.GetProperty("averageWatchDuration").GetDouble(), 6);
        Assert.Equal(1d / 3d, beforeTotal.GetProperty("completionRate").GetDouble(), 6);
        Assert.Equal(JsonValueKind.Null, beforeTotal.GetProperty("updatedAt").ValueKind);
        Assert.Equal(0, beforeRecalculation.GetProperty("intervals").GetProperty("day").GetProperty("viewsCount").GetInt64());

        await RecalculateAsync(factory);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var rows = await db.VideoStatsHourly.Where(item => item.VideoId == videoId).ToListAsync();
            var row = Assert.Single(rows);
            Assert.Equal(3, row.ViewsCount);
            Assert.Equal(1, row.CompletedViewsCount);
            Assert.Equal(160L, row.WatchSecondsTotal);
            Assert.Equal(1, row.ImpressionsCount);
        }

        var afterRecalculation = await GetStatsAsync(client, owner.AccessToken, videoId);
        var afterTotal = afterRecalculation.GetProperty("total");
        Assert.NotEqual(JsonValueKind.Null, afterTotal.GetProperty("updatedAt").ValueKind);
        foreach (var intervalName in new[] { "hour", "day", "week", "month" })
        {
            var interval = afterRecalculation.GetProperty("intervals").GetProperty(intervalName);
            Assert.Equal(3, interval.GetProperty("viewsCount").GetInt64());
            Assert.Equal(3, interval.GetProperty("uniqueViewersCount").GetInt32());
            Assert.Equal(1, interval.GetProperty("impressionsCount").GetInt64());
            Assert.Equal(160d / 3d, interval.GetProperty("averageWatchDuration").GetDouble(), 6);
            Assert.Equal(1d / 3d, interval.GetProperty("completionRate").GetDouble(), 6);
        }

        await RecalculateAsync(factory);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            Assert.Equal(1, await db.VideoStatsHourly.CountAsync(item => item.VideoId == videoId));

            var video = await db.Videos.SingleAsync(item => item.Id == videoId);
            video.ViewsCount = 999;
            var row = await db.VideoStatsHourly.SingleAsync(item => item.VideoId == videoId);
            row.ViewsCount = 999;
            row.CompletedViewsCount = 0;
            await db.SaveChangesAsync();
        }

        await RecalculateAsync(factory);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var video = await db.Videos.SingleAsync(item => item.Id == videoId);
            Assert.Equal(3L, video.ViewsCount);
            var row = await db.VideoStatsHourly.SingleAsync(item => item.VideoId == videoId);
            Assert.Equal(3, row.ViewsCount);
            Assert.Equal(1, row.CompletedViewsCount);
        }

        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedAsync(client, HttpMethod.Get,
            $"/api/videos/{videoId}/stats", viewer.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAuthorizedAsync(client, HttpMethod.Get,
            $"/api/videos/{videoId}/stats", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedAsync(client, HttpMethod.Get,
            $"/api/videos/{Guid.NewGuid()}/stats", owner.AccessToken)).StatusCode);
    }

    [Fact]
    public async Task Stats_DoesNotSumUniqueViewersAcrossHours_AndDropsStaleBuckets()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

        var owner = await RegisterAsync(client, "statsuniqueowner");
        var viewer = await RegisterAsync(client, "statsuniqueviewer");
        var categoryId = await AddCategoryAsync(factory);
        var videoId = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId, durationSeconds: 100);

        var previousSession = await QualifyViewAsync(factory, client, videoId, viewer.AccessToken, 30);
        var currentSession = await QualifyViewAsync(factory, client, videoId, viewer.AccessToken, 30);

        var previousHour = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, DateTime.UtcNow.Day,
            DateTime.UtcNow.Hour, 0, 0, DateTimeKind.Utc).AddHours(-2);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var previousView = await db.VideoViews.SingleAsync(item => item.SessionId == previousSession);
            previousView.QualifiedAt = previousHour.AddMinutes(10);
            previousView.LastProgressAt = previousHour.AddMinutes(10);
            await db.SaveChangesAsync();
        }

        await RecalculateAsync(factory);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var rows = await db.VideoStatsHourly
                .Where(item => item.VideoId == videoId)
                .OrderBy(item => item.HourStart)
                .ToListAsync();
            Assert.Equal(2, rows.Count);
            Assert.Equal(previousHour, rows[0].HourStart);
            Assert.Equal(1, rows[0].ViewsCount);
            Assert.Equal(1, rows[1].ViewsCount);
        }

        var stats = await GetStatsAsync(client, owner.AccessToken, videoId);
        var total = stats.GetProperty("total");
        Assert.Equal(2, total.GetProperty("viewsCount").GetInt64());
        Assert.Equal(1, total.GetProperty("uniqueViewersCount").GetInt32());
        var day = stats.GetProperty("intervals").GetProperty("day");
        Assert.Equal(2, day.GetProperty("viewsCount").GetInt64());
        Assert.Equal(1, day.GetProperty("uniqueViewersCount").GetInt32());
        var hour = stats.GetProperty("intervals").GetProperty("hour");
        Assert.Equal(1, hour.GetProperty("viewsCount").GetInt64());
        Assert.Equal(1, hour.GetProperty("uniqueViewersCount").GetInt32());

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var previousView = await db.VideoViews.SingleAsync(item => item.SessionId == previousSession);
            previousView.IsQualified = false;
            previousView.QualifiedAt = null;
            await db.SaveChangesAsync();
        }

        await RecalculateAsync(factory);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var rows = await db.VideoStatsHourly.Where(item => item.VideoId == videoId).ToListAsync();
            var row = Assert.Single(rows);
            Assert.NotEqual(previousHour, row.HourStart);
            var video = await db.Videos.SingleAsync(item => item.Id == videoId);
            Assert.Equal(1L, video.ViewsCount);
            var currentView = await db.VideoViews.SingleAsync(item => item.SessionId == currentSession);
            Assert.True(currentView.IsQualified);
        }
    }

    [Fact]
    public async Task Stats_RecalculatesWeekAndMonthIntervals()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

        var owner = await RegisterAsync(client, "statsmonthowner");
        var categoryId = await AddCategoryAsync(factory);
        var videoId = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId, durationSeconds: 100);

        var now = DateTime.UtcNow;
        var threeDaysAgo = FloorToHour(now.AddDays(-3));
        var tenDaysAgo = FloorToHour(now.AddDays(-10));
        var twentyDaysAgo = FloorToHour(now.AddDays(-20));
        var fifteenDaysAgo = FloorToHour(now.AddDays(-15));

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.VideoViews.Add(new VideoView
            {
                Id = Guid.NewGuid(),
                VideoId = videoId,
                SessionId = Guid.NewGuid(),
                ViewedAt = threeDaysAgo,
                LastProgressAt = threeDaysAgo,
                QualifiedAt = threeDaysAgo.AddMinutes(5),
                WatchedSeconds = 30,
                IsQualified = true,
                Source = VideoViewSource.Feed
            });
            db.VideoViews.Add(new VideoView
            {
                Id = Guid.NewGuid(),
                VideoId = videoId,
                SessionId = Guid.NewGuid(),
                ViewedAt = tenDaysAgo,
                LastProgressAt = tenDaysAgo,
                QualifiedAt = tenDaysAgo.AddMinutes(5),
                WatchedSeconds = 40,
                IsQualified = true,
                Source = VideoViewSource.Feed
            });
            db.VideoViews.Add(new VideoView
            {
                Id = Guid.NewGuid(),
                VideoId = videoId,
                SessionId = Guid.NewGuid(),
                ViewedAt = twentyDaysAgo,
                LastProgressAt = twentyDaysAgo,
                QualifiedAt = twentyDaysAgo.AddMinutes(5),
                WatchedSeconds = 100,
                IsQualified = true,
                IsCompleted = true,
                Source = VideoViewSource.Feed
            });

            var oldFeedSession = new FeedSession
            {
                Id = Guid.NewGuid(),
                Source = VideoViewSource.Feed,
                CreatedAt = fifteenDaysAgo,
                ExpiresAt = fifteenDaysAgo.AddHours(1)
            };
            var recentFeedSession = new FeedSession
            {
                Id = Guid.NewGuid(),
                Source = VideoViewSource.Feed,
                CreatedAt = threeDaysAgo,
                ExpiresAt = threeDaysAgo.AddHours(1)
            };
            db.FeedSessions.Add(oldFeedSession);
            db.FeedSessions.Add(recentFeedSession);
            db.FeedImpressions.Add(new FeedImpression
            {
                Id = Guid.NewGuid(),
                FeedSessionId = oldFeedSession.Id,
                VideoId = videoId,
                Source = VideoViewSource.Feed,
                Position = 0,
                CreatedAt = fifteenDaysAgo.AddMinutes(1)
            });
            db.FeedImpressions.Add(new FeedImpression
            {
                Id = Guid.NewGuid(),
                FeedSessionId = recentFeedSession.Id,
                VideoId = videoId,
                Source = VideoViewSource.Feed,
                Position = 0,
                CreatedAt = threeDaysAgo.AddMinutes(1)
            });
            await db.SaveChangesAsync();
        }

        await RecalculateAsync(factory);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var rows = await db.VideoStatsHourly
                .Where(item => item.VideoId == videoId)
                .OrderBy(item => item.HourStart)
                .ToListAsync();
            Assert.Equal(4, rows.Count);
            Assert.Equal(twentyDaysAgo, rows[0].HourStart);
            Assert.Equal(fifteenDaysAgo, rows[1].HourStart);
            Assert.Equal(tenDaysAgo, rows[2].HourStart);
            Assert.Equal(threeDaysAgo, rows[3].HourStart);
        }

        var stats = await GetStatsAsync(client, owner.AccessToken, videoId);
        var total = stats.GetProperty("total");
        Assert.Equal(3, total.GetProperty("viewsCount").GetInt64());
        Assert.Equal(3, total.GetProperty("uniqueViewersCount").GetInt32());

        var hour = stats.GetProperty("intervals").GetProperty("hour");
        Assert.Equal(0, hour.GetProperty("viewsCount").GetInt64());
        var day = stats.GetProperty("intervals").GetProperty("day");
        Assert.Equal(0, day.GetProperty("viewsCount").GetInt64());

        var week = stats.GetProperty("intervals").GetProperty("week");
        Assert.Equal(1, week.GetProperty("viewsCount").GetInt64());
        Assert.Equal(1, week.GetProperty("uniqueViewersCount").GetInt32());
        Assert.Equal(1, week.GetProperty("impressionsCount").GetInt64());
        Assert.Equal(30d, week.GetProperty("averageWatchDuration").GetDouble(), 6);
        Assert.Equal(0d, week.GetProperty("completionRate").GetDouble(), 6);

        var month = stats.GetProperty("intervals").GetProperty("month");
        Assert.Equal(3, month.GetProperty("viewsCount").GetInt64());
        Assert.Equal(3, month.GetProperty("uniqueViewersCount").GetInt32());
        Assert.Equal(2, month.GetProperty("impressionsCount").GetInt64());
        Assert.Equal(170d / 3d, month.GetProperty("averageWatchDuration").GetDouble(), 6);
        Assert.Equal(1d / 3d, month.GetProperty("completionRate").GetDouble(), 6);
    }

    private static DateTime FloorToHour(DateTime value)
    {
        var utc = value.Kind == DateTimeKind.Utc ? value : value.ToUniversalTime();
        return new DateTime(utc.Year, utc.Month, utc.Day, utc.Hour, 0, 0, DateTimeKind.Utc);
    }

    private static async Task<Guid> QualifyViewAsync(
        AuthApiFactory factory,
        HttpClient client,
        Guid videoId,
        string? accessToken,
        int watchedSeconds,
        bool complete = false)
    {
        var sessionId = await CreatePlaybackSessionAsync(client, videoId, accessToken);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var session = await db.VideoPlaybackSessions.SingleAsync(item => item.Id == sessionId);
            session.CreatedAt = session.CreatedAt.AddSeconds(-120);
            await db.SaveChangesAsync();
        }

        var response = await SendProgressAsync(client, videoId, sessionId, watchedSeconds, accessToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.True(body.GetProperty("isQualified").GetBoolean());

        if (complete)
        {
            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var view = await db.VideoViews.SingleAsync(item => item.SessionId == sessionId);
                view.LastProgressAt = (view.LastProgressAt ?? DateTime.UtcNow).AddSeconds(-40);
                await db.SaveChangesAsync();
            }

            var completion = await SendProgressAsync(client, videoId, sessionId, watchedSeconds, accessToken);
            Assert.Equal(HttpStatusCode.OK, completion.StatusCode);
            var completionBody = await completion.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
            Assert.True(completionBody.GetProperty("isCompleted").GetBoolean());
        }

        return sessionId;
    }

    private static async Task RecalculateAsync(AuthApiFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var helper = scope.ServiceProvider.GetRequiredService<VideoStatsHelper>();
        await helper.RecalculateAsync();
    }

    private static async Task<JsonElement> GetStatsAsync(HttpClient client, string accessToken, Guid videoId)
    {
        var response = await SendAuthorizedAsync(client, HttpMethod.Get, $"/api/videos/{videoId}/stats", accessToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
    }

    private static async Task<JsonElement> GetFeedAsync(HttpClient client, string? accessToken, string query)
    {
        var response = await SendAuthorizedAsync(client, HttpMethod.Get, $"/api/videos{query}", accessToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
    }

    private static async Task<Guid> CreatePlaybackSessionAsync(HttpClient client, Guid videoId, string? accessToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/videos/{videoId}/playback-sessions");
        if (!string.IsNullOrEmpty(accessToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        return body.GetProperty("sessionId").GetGuid();
    }

    private static Task<HttpResponseMessage> SendProgressAsync(
        HttpClient client,
        Guid videoId,
        Guid sessionId,
        int watchedSeconds,
        string? accessToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/videos/{videoId}/views/progress")
        {
            Content = JsonContent.Create(new { sessionId, watchedSeconds })
        };
        if (!string.IsNullOrEmpty(accessToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        return client.SendAsync(request);
    }

    private static Task<HttpResponseMessage> SendImpressionsAsync(
        HttpClient client,
        string? accessToken,
        Guid feedSessionId,
        Guid videoId,
        int position)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/feed/impressions")
        {
            Content = JsonContent.Create(new
            {
                feedSessionId,
                items = new[] { new { videoId, position } }
            })
        };
        if (!string.IsNullOrEmpty(accessToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        return client.SendAsync(request);
    }

    private static async Task<Guid> AddCategoryAsync(AuthApiFactory factory)
    {
        var categoryId = Guid.NewGuid();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.Categories.Add(new Category { Id = categoryId, Name = "Stats category" });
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
}
