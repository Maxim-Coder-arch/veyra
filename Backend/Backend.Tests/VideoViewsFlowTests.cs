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

public class VideoViewsFlowTests
{
    private const string Password = "StrongPassword123456";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task AnonymousId_LinksSeparateSessionsAndNeverReplacesAuthenticatedIdentity()
    {
        await using var factory = new AuthApiFactory();
        using var client = WatchTestSupport.CreateClient(factory);
        var owner = await RegisterAsync(client, "anonymousidentityowner");
        var category = await AddCategoryAsync(factory);
        var videoId = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, category);
        var anonymousId = Guid.NewGuid();
        var url = $"/api/videos/{videoId}/playback-sessions";

        async Task<Guid> StartAsync(string? accessToken)
        {
            using var response = await WatchTestSupport.SendAuthorizedJsonAsync(
                client, HttpMethod.Post, url, accessToken, new { anonymousViewerId = anonymousId.ToString("D") });
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            return (await WatchTestSupport.ReadJsonAsync(response)).GetProperty("sessionId").GetGuid();
        }

        var guest1 = await StartAsync(null);
        var guest2 = await StartAsync(null);
        var signedIn = await StartAsync(owner.AccessToken);
        var signInDuringPlayback = await StartAsync(null);
        Assert.NotEqual(guest1, guest2);
        foreach (var sessionId in new[] { guest1, guest2, signInDuringPlayback })
        {
            Assert.Equal(HttpStatusCode.OK, (await SendProgressAsync(client, videoId, sessionId, 1, null)).StatusCode);
        }

        Assert.Equal(HttpStatusCode.OK, (await SendProgressAsync(client, videoId, signedIn, 1, owner.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendProgressAsync(client, videoId, signInDuringPlayback, 2, owner.AccessToken)).StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var sessions = await db.VideoPlaybackSessions.ToDictionaryAsync(session => session.Id);
        Assert.Null(sessions[signedIn].AnonymousViewerId);
        Assert.Equal(anonymousId, sessions[guest1].AnonymousViewerId);
        Assert.Equal(anonymousId, sessions[guest2].AnonymousViewerId);
        var views = await db.VideoViews.Where(view => view.SessionId != null).ToDictionaryAsync(view => view.SessionId!.Value);
        Assert.Equal(4, views.Count);
        foreach (var sessionId in new[] { guest1, guest2 })
        {
            Assert.Equal(anonymousId, views[sessionId].AnonymousViewerId);
            Assert.Null(views[sessionId].UserId);
        }
        foreach (var sessionId in new[] { signedIn, signInDuringPlayback })
        {
            Assert.Null(views[sessionId].AnonymousViewerId);
            Assert.Equal(owner.UserId, views[sessionId].UserId);
        }
    }

    [Fact]
    public async Task AnonymousId_RejectsInvalidValuesAndCannotGrantPrivateVideoAccess()
    {
        await using var factory = new AuthApiFactory();
        using var client = WatchTestSupport.CreateClient(factory);
        var owner = await RegisterAsync(client, "privateidentityowner");
        var category = await AddCategoryAsync(factory);
        var videoId = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, category);
        var privateVideoId = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, category,
            visibility: VideoVisibility.Private);

        foreach (var anonymousViewerId in new[] { "", "not-a-guid", Guid.Empty.ToString("D"),
            Guid.NewGuid().ToString("N"), " " + Guid.NewGuid().ToString("D"), new string('a', 1000) })
        {
            using var malformed = await client.PostAsJsonAsync($"/api/videos/{videoId}/playback-sessions",
                new { anonymousViewerId });
            Assert.Equal(HttpStatusCode.BadRequest, malformed.StatusCode);
        }

        using var forbidden = await client.PostAsJsonAsync($"/api/videos/{privateVideoId}/playback-sessions",
            new { anonymousViewerId = owner.UserId.ToString("D") });
        Assert.Equal(HttpStatusCode.NotFound, forbidden.StatusCode);
    }

    [Fact]
    public async Task Progress_Qualifies_IsIdempotent_AndClampsForgedProgress()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

        var owner = await RegisterAsync(client, "viewsowner");
        var categoryId = await AddCategoryAsync(factory);
        var videoId = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId, durationSeconds: 120);

        var sessionId = await CreatePlaybackSessionAsync(client, videoId, null);
        Assert.Equal(0L, await GetViewsCountAsync(factory, videoId));
        Assert.Equal(0, await CountViewsAsync(factory, videoId));

        await ShiftSessionClockAsync(factory, sessionId, 10);
        var first = await SendProgressAsync(client, videoId, sessionId, 10, null);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        var firstBody = await first.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal(10, firstBody.GetProperty("watchedSeconds").GetInt32());
        Assert.False(firstBody.GetProperty("isQualified").GetBoolean());
        Assert.False(firstBody.GetProperty("isCompleted").GetBoolean());
        Assert.Equal(0L, await GetViewsCountAsync(factory, videoId));
        Assert.Equal(1, await CountViewsAsync(factory, videoId));

        var repeated = await SendProgressAsync(client, videoId, sessionId, 10, null);
        Assert.Equal(HttpStatusCode.OK, repeated.StatusCode);
        var repeatedBody = await repeated.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal(10, repeatedBody.GetProperty("watchedSeconds").GetInt32());
        Assert.False(repeatedBody.GetProperty("isQualified").GetBoolean());
        Assert.Equal(0L, await GetViewsCountAsync(factory, videoId));
        Assert.Equal(1, await CountViewsAsync(factory, videoId));

        var forged = await SendProgressAsync(client, videoId, sessionId, 120, null);
        Assert.Equal(HttpStatusCode.OK, forged.StatusCode);
        var forgedBody = await forged.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.InRange(forgedBody.GetProperty("watchedSeconds").GetInt32(), 15, 20);
        Assert.False(forgedBody.GetProperty("isQualified").GetBoolean());
        Assert.Equal(0L, await GetViewsCountAsync(factory, videoId));

        await ShiftViewClockAsync(factory, sessionId, 25);
        var qualified = await SendProgressAsync(client, videoId, sessionId, 45, null);
        var qualifiedBody = await qualified.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal(40, qualifiedBody.GetProperty("watchedSeconds").GetInt32());
        Assert.True(qualifiedBody.GetProperty("isQualified").GetBoolean());
        Assert.False(qualifiedBody.GetProperty("isCompleted").GetBoolean());
        Assert.Equal(1L, await GetViewsCountAsync(factory, videoId));

        var qualifiedAgain = await SendProgressAsync(client, videoId, sessionId, 40, null);
        var qualifiedAgainBody = await qualifiedAgain.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal(40, qualifiedAgainBody.GetProperty("watchedSeconds").GetInt32());
        Assert.True(qualifiedAgainBody.GetProperty("isQualified").GetBoolean());
        Assert.Equal(1L, await GetViewsCountAsync(factory, videoId));
        Assert.Equal(1, await CountViewsAsync(factory, videoId));

        await ShiftViewClockAsync(factory, sessionId, 20);
        var middle = await SendProgressAsync(client, videoId, sessionId, 65, null);
        var middleBody = await middle.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal(60, middleBody.GetProperty("watchedSeconds").GetInt32());
        Assert.False(middleBody.GetProperty("isCompleted").GetBoolean());

        await ShiftViewClockAsync(factory, sessionId, 20);
        var late = await SendProgressAsync(client, videoId, sessionId, 85, null);
        var lateBody = await late.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal(80, lateBody.GetProperty("watchedSeconds").GetInt32());
        Assert.False(lateBody.GetProperty("isCompleted").GetBoolean());

        await ShiftViewClockAsync(factory, sessionId, 20);
        var nearEnd = await SendProgressAsync(client, videoId, sessionId, 105, null);
        var nearEndBody = await nearEnd.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal(100, nearEndBody.GetProperty("watchedSeconds").GetInt32());
        Assert.False(nearEndBody.GetProperty("isCompleted").GetBoolean());

        await ShiftViewClockAsync(factory, sessionId, 20);
        var completed = await SendProgressAsync(client, videoId, sessionId, 125, null);
        var completedBody = await completed.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal(120, completedBody.GetProperty("watchedSeconds").GetInt32());
        Assert.True(completedBody.GetProperty("isCompleted").GetBoolean());
        Assert.True(completedBody.GetProperty("isQualified").GetBoolean());
        Assert.Equal(1L, await GetViewsCountAsync(factory, videoId));

        var secondSession = await CreatePlaybackSessionAsync(client, videoId, null);
        await ShiftSessionClockAsync(factory, secondSession, 30);
        var repeatView = await SendProgressAsync(client, videoId, secondSession, 30, null);
        var repeatBody = await repeatView.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.True(repeatBody.GetProperty("isQualified").GetBoolean());
        Assert.NotEqual(sessionId, repeatBody.GetProperty("sessionId").GetGuid());
        Assert.Equal(2L, await GetViewsCountAsync(factory, videoId));
        Assert.Equal(2, await CountViewsAsync(factory, videoId));

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var views = await db.VideoViews.Where(view => view.VideoId == videoId).ToListAsync();
            Assert.Equal(2, views.Count);
            Assert.All(views, view =>
            {
                Assert.True(view.IsQualified);
                Assert.NotNull(view.SessionId);
                Assert.NotNull(view.QualifiedAt);
                Assert.NotNull(view.LastProgressAt);
                Assert.Null(view.UserId);
            });
        }
    }

    [Fact]
    public async Task Short_QualifiesAtHalfDuration()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

        var owner = await RegisterAsync(client, "shortsowner");
        var categoryId = await AddCategoryAsync(factory);
        var videoId = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId,
            durationSeconds: 10, contentType: VideoContentType.Short);

        var sessionId = await CreatePlaybackSessionAsync(client, videoId, null);
        await ShiftSessionClockAsync(factory, sessionId, 4);

        var below = await SendProgressAsync(client, videoId, sessionId, 4, null);
        var belowBody = await below.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal(4, belowBody.GetProperty("watchedSeconds").GetInt32());
        Assert.False(belowBody.GetProperty("isQualified").GetBoolean());
        Assert.Equal(0L, await GetViewsCountAsync(factory, videoId));

        var atHalf = await SendProgressAsync(client, videoId, sessionId, 5, null);
        var atHalfBody = await atHalf.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal(5, atHalfBody.GetProperty("watchedSeconds").GetInt32());
        Assert.True(atHalfBody.GetProperty("isQualified").GetBoolean());
        Assert.Equal(1L, await GetViewsCountAsync(factory, videoId));
    }

    [Fact]
    public async Task Progress_ValidatesSessionOwnership_ExpiryAndVideoAccess()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

        var owner = await RegisterAsync(client, "viewaccessowner");
        var viewer = await RegisterAsync(client, "viewaccessviewer");
        var categoryId = await AddCategoryAsync(factory);
        var videoA = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId, durationSeconds: 60);
        var videoB = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId, durationSeconds: 60);

        var viewerSession = await CreatePlaybackSessionAsync(client, videoA, viewer.AccessToken);

        Assert.Equal(HttpStatusCode.NotFound,
            (await SendProgressAsync(client, videoA, viewerSession, 5, owner.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await SendProgressAsync(client, videoA, viewerSession, 5, null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await SendProgressAsync(client, videoB, viewerSession, 5, viewer.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await SendProgressAsync(client, videoA, Guid.NewGuid(), 5, viewer.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await SendProgressAsync(client, videoA, Guid.Empty, 5, viewer.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await SendProgressAsync(client, videoA, viewerSession, -1, viewer.AccessToken)).StatusCode);

        var expiredSession = await CreatePlaybackSessionAsync(client, videoA, viewer.AccessToken);
        await ExpireSessionAsync(factory, expiredSession);
        Assert.Equal(HttpStatusCode.NotFound,
            (await SendProgressAsync(client, videoA, expiredSession, 5, viewer.AccessToken)).StatusCode);

        var anonymousSession = await CreatePlaybackSessionAsync(client, videoA, null);
        Assert.Equal(HttpStatusCode.OK,
            (await SendProgressAsync(client, videoA, anonymousSession, 3, null)).StatusCode);

        Assert.Equal(HttpStatusCode.OK,
            (await SendProgressAsync(client, videoA, viewerSession, 4, viewer.AccessToken)).StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var anonymousView = await db.VideoViews.SingleAsync(view => view.SessionId == anonymousSession);
            Assert.Null(anonymousView.UserId);
            var viewerView = await db.VideoViews.SingleAsync(view => view.SessionId == viewerSession);
            Assert.Equal(viewer.UserId, viewerView.UserId);
        }

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var video = await db.Videos.SingleAsync(item => item.Id == videoA);
            video.Visibility = VideoVisibility.Private;
            await db.SaveChangesAsync();
        }

        Assert.Equal(HttpStatusCode.NotFound,
            (await SendProgressAsync(client, videoA, viewerSession, 5, viewer.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await SendProgressAsync(client, videoA, anonymousSession, 5, null)).StatusCode);

        var ownerSession = await CreatePlaybackSessionAsync(client, videoA, owner.AccessToken);
        Assert.Equal(HttpStatusCode.OK,
            (await SendProgressAsync(client, videoA, ownerSession, 5, owner.AccessToken)).StatusCode);
    }

    [Fact]
    public async Task Progress_RapidRequests_DoNotAccumulateTolerance()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

        var owner = await RegisterAsync(client, "rapidowner");
        var categoryId = await AddCategoryAsync(factory);
        var videoId = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId, durationSeconds: 120);

        var sessionId = await CreatePlaybackSessionAsync(client, videoId, null);

        for (var attempt = 0; attempt < 20; attempt++)
        {
            var response = await SendProgressAsync(client, videoId, sessionId, 120, null);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
            Assert.Equal(5, body.GetProperty("watchedSeconds").GetInt32());
            Assert.False(body.GetProperty("isQualified").GetBoolean());
        }

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var view = await db.VideoViews.SingleAsync(item => item.SessionId == sessionId);
            Assert.Equal(5, view.WatchedSeconds);
            Assert.Equal(5, view.ToleranceUsedSeconds);
        }

        Assert.Equal(0L, await GetViewsCountAsync(factory, videoId));
    }

    [Fact]
    public async Task PlaybackSource_IsValidatedAndStoredInVideoView()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

        var owner = await RegisterAsync(client, "sourceowner");
        var categoryId = await AddCategoryAsync(factory);
        var videoId = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId, durationSeconds: 60);

        var feedSessionId = await CreatePlaybackSessionAsync(client, videoId, null, "?source=Feed");
        Assert.Equal(HttpStatusCode.OK,
            (await SendProgressAsync(client, videoId, feedSessionId, 3, null)).StatusCode);

        var defaultSessionId = await CreatePlaybackSessionAsync(client, videoId, null);
        Assert.Equal(HttpStatusCode.OK,
            (await SendProgressAsync(client, videoId, defaultSessionId, 3, null)).StatusCode);

        Assert.Equal(HttpStatusCode.BadRequest,
            (await SendPlaybackSessionRequestAsync(client, videoId, "?source=Unknown")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await SendPlaybackSessionRequestAsync(client, videoId, "?source=999")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await SendPlaybackSessionRequestAsync(client, videoId, "?source=NotASource")).StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var feedView = await db.VideoViews.SingleAsync(item => item.SessionId == feedSessionId);
            Assert.Equal(VideoViewSource.Feed, feedView.Source);
            var defaultView = await db.VideoViews.SingleAsync(item => item.SessionId == defaultSessionId);
            Assert.Equal(VideoViewSource.Direct, defaultView.Source);
            var session = await db.VideoPlaybackSessions.SingleAsync(item => item.Id == feedSessionId);
            Assert.Equal(VideoViewSource.Feed, session.Source);
        }
    }

    private static async Task<Guid> CreatePlaybackSessionAsync(
        HttpClient client,
        Guid videoId,
        string? accessToken,
        string query = "")
    {
        var response = await SendPlaybackSessionRequestAsync(client, videoId, query, accessToken);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        return body.GetProperty("sessionId").GetGuid();
    }

    private static Task<HttpResponseMessage> SendPlaybackSessionRequestAsync(
        HttpClient client,
        Guid videoId,
        string query,
        string? accessToken = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/videos/{videoId}/playback-sessions{query}");
        if (!string.IsNullOrEmpty(accessToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        return client.SendAsync(request);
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

    private static async Task ShiftSessionClockAsync(AuthApiFactory factory, Guid sessionId, int seconds)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var session = await db.VideoPlaybackSessions.SingleAsync(item => item.Id == sessionId);
        session.CreatedAt = session.CreatedAt.AddSeconds(-seconds);
        await db.SaveChangesAsync();
    }

    private static async Task ExpireSessionAsync(AuthApiFactory factory, Guid sessionId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var session = await db.VideoPlaybackSessions.SingleAsync(item => item.Id == sessionId);
        session.ExpiresAt = DateTime.UtcNow.AddMinutes(-1);
        await db.SaveChangesAsync();
    }

    private static async Task ShiftViewClockAsync(AuthApiFactory factory, Guid sessionId, int seconds)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var view = await db.VideoViews.SingleAsync(item => item.SessionId == sessionId);
        view.LastProgressAt = (view.LastProgressAt ?? DateTime.UtcNow).AddSeconds(-seconds);
        await db.SaveChangesAsync();
    }

    private static async Task<long> GetViewsCountAsync(AuthApiFactory factory, Guid videoId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.Videos.Where(item => item.Id == videoId).Select(item => item.ViewsCount).SingleAsync();
    }

    private static async Task<int> CountViewsAsync(AuthApiFactory factory, Guid videoId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.VideoViews.CountAsync(view => view.VideoId == videoId);
    }

    private static async Task<Guid> AddCategoryAsync(AuthApiFactory factory)
    {
        var categoryId = Guid.NewGuid();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.Categories.Add(new Category { Id = categoryId, Name = "Views category" });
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
