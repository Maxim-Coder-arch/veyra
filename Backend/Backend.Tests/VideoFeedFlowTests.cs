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
    public async Task Feed_ContentTypeFilter_AppliesBeforePaginationAndPreservesLegacyFeed()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();
        var owner = await RegisterAsync(client, "shorts-feed-owner");
        var category = await AddCategoryAsync(factory, "Shorts");
        var now = new DateTime(2026, 12, 18, 12, 0, 0, DateTimeKind.Utc);

        var newer = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, category,
            createdAt: now, contentType: VideoContentType.Short);
        var older = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, category,
            createdAt: now.AddMinutes(-2), contentType: VideoContentType.Short);
        var regular = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, category,
            createdAt: now.AddMinutes(-1));
        await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, category, contentType: VideoContentType.Short,
            createdAt: now.AddMinutes(1), visibility: VideoVisibility.Private);
        await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, category, contentType: VideoContentType.Short,
            createdAt: now.AddMinutes(2), status: VideoStatus.Processing);

        var first = await GetFeedAsync(client, null, "?contentType=Short&limit=1");
        Assert.Equal(newer, first.GetProperty("items")[0].GetProperty("video").GetProperty("videoId").GetGuid());
        Assert.True(first.GetProperty("hasMore").GetBoolean());
        var sessionId = first.GetProperty("feedSessionId").GetGuid();
        var cursor = Uri.EscapeDataString(first.GetProperty("nextCursor").GetString()!);

        var next = await GetFeedAsync(client, null,
            $"?contentType=Short&limit=1&feedSessionId={sessionId}&cursor={cursor}");
        Assert.Equal(sessionId, next.GetProperty("feedSessionId").GetGuid());
        var item = Assert.Single(next.GetProperty("items").EnumerateArray());
        Assert.Equal(older, item.GetProperty("video").GetProperty("videoId").GetGuid());
        Assert.Equal(1, item.GetProperty("position").GetInt32());
        Assert.False(next.GetProperty("hasMore").GetBoolean());

        var unfiltered = await GetFeedAsync(client, null, "");
        Assert.Contains(unfiltered.GetProperty("items").EnumerateArray(),
            item => item.GetProperty("video").GetProperty("videoId").GetGuid() == regular);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/videos?contentType=99")).StatusCode);
    }

    [Fact]
    public async Task Feed_CategoryFilter_AppliesBeforeCursorAndKeepsPrivateVideosHidden()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();
        var owner = await RegisterAsync(client, "feed-category-owner");
        var category = await AddCategoryAsync(factory, "Selected category");
        var otherCategory = await AddCategoryAsync(factory, "Other category");
        var now = DateTime.UtcNow;

        var newer = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, category, createdAt: now.AddMinutes(-1));
        var older = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, category, createdAt: now.AddMinutes(-3));
        await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, otherCategory, createdAt: now);
        await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, category, createdAt: now, visibility: VideoVisibility.Private);

        var first = await GetFeedAsync(client, null, $"?categoryId={category}&limit=1");
        Assert.Equal(newer, first.GetProperty("items")[0].GetProperty("video").GetProperty("videoId").GetGuid());
        var cursor = Uri.EscapeDataString(first.GetProperty("nextCursor").GetString()!);
        var session = first.GetProperty("feedSessionId").GetGuid();
        var second = await GetFeedAsync(client, null, $"?categoryId={category}&limit=1&cursor={cursor}&feedSessionId={session}");
        Assert.False(second.GetProperty("hasMore").GetBoolean());
        Assert.Equal(older, second.GetProperty("items")[0].GetProperty("video").GetProperty("videoId").GetGuid());
    }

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

    [Fact]
    public async Task Home_Separates_Shorts_And_Paginates_In_One_Trackable_Session()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        var owner = await RegisterAsync(client, "homeowner");
        var viewer = await RegisterAsync(client, "homeviewer");
        var category = await AddCategoryAsync(factory, "Home");
        var now = DateTime.UtcNow;
        var regular = new HashSet<Guid>();

        for (var index = 0; index < 23; index++)
        {
            regular.Add(await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, category,
                createdAt: now.AddMinutes(-index - 1)));
        }

        for (var index = 0; index < 9; index++)
        {
            await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, category,
                contentType: VideoContentType.Short, createdAt: now.AddMinutes(-index - 1));
        }

        var diverse = await TestVideoSeeder.SeedVideoAsync(factory, viewer.UserId, category,
            createdAt: now.AddDays(-4));
        regular.Add(diverse);
        await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, category, visibility: VideoVisibility.Unlisted);
        await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, category, visibility: VideoVisibility.Private);
        await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, category, status: VideoStatus.Processing);

        // A stale lifetime hit should not automatically outrank fresh videos.
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var video = await db.Videos.SingleAsync(video => video.Id == diverse);
            video.ViewsCount = 100_000;
            video.PublishedAt = now.AddDays(-30);
            await db.SaveChangesAsync();
        }

        var first = await GetHomeAsync(client);
        Assert.Equal("Popular", first.GetProperty("mode").GetString());
        Assert.Equal("home-v1", first.GetProperty("algorithmVersion").GetString());
        var firstVideos = ReadHomeItems(first, "items", "Video");
        var shorts = ReadHomeItems(first, "shorts", "Short");
        Assert.Equal(20, firstVideos.Length);
        Assert.Equal(8, shorts.Length);
        Assert.Equal(Enumerable.Range(0, 28), shorts.Concat(firstVideos).Select(item => item.Position));
        Assert.Equal(diverse, firstVideos[1].VideoId);
        Assert.True(first.GetProperty("hasMore").GetBoolean());

        var session = first.GetProperty("feedSessionId").GetGuid();
        var cursor = first.GetProperty("nextCursor").GetString();
        var path = $"?feedSessionId={session}&cursor={cursor}";
        var second = await GetHomeAsync(client, query: path);
        var secondVideos = ReadHomeItems(second, "items", "Video");
        Assert.Equal(session, second.GetProperty("feedSessionId").GetGuid());
        Assert.Empty(second.GetProperty("shorts").EnumerateArray());
        Assert.False(second.GetProperty("hasMore").GetBoolean());
        Assert.Equal(JsonValueKind.Null, second.GetProperty("nextCursor").ValueKind);
        Assert.Equal(4, secondVideos.Length);
        Assert.Equal(24, firstVideos.Concat(secondVideos).Select(item => item.VideoId).Distinct().Count());
        Assert.All(firstVideos.Concat(secondVideos), item => Assert.Contains(item.VideoId, regular));
        Assert.Equal(secondVideos, ReadHomeItems(await GetHomeAsync(client, query: path), "items", "Video"));

        var tracked = new[] { shorts[0], secondVideos[0] };
        using var impressions = await client.PostAsJsonAsync("/api/feed/impressions", new
        {
            feedSessionId = session,
            items = tracked.Select(item => new { videoId = item.VideoId, position = item.Position })
        });
        Assert.Equal(HttpStatusCode.OK, impressions.StatusCode);
        var accepted = await impressions.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal(2, accepted.GetProperty("acceptedCount").GetInt32());
        using var click = await client.PostAsJsonAsync("/api/feed/clicks", new { feedSessionId = session, videoId = tracked[0].VideoId });
        Assert.Equal(HttpStatusCode.OK, click.StatusCode);

        using var foreign = await SendAuthorizedAsync(client, HttpMethod.Get, $"/api/feed/home{path}", viewer.AccessToken);
        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
        using var invalid = await client.GetAsync("/api/feed/home?cursor=28");
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        var legacy = await GetFeedAsync(client, null, $"?limit=1&feedSessionId={session}");
        Assert.NotEqual(session, legacy.GetProperty("feedSessionId").GetGuid());
    }

    [Fact]
    public async Task Home_Personalizes_After_Five_Distinct_Qualified_Views_And_Fills_With_Popular()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        var owner = await RegisterAsync(client, "homehistoryowner");
        var viewer = await RegisterAsync(client, "homehistoryviewer");
        var interest = await AddCategoryAsync(factory, "Interested");
        var trending = await AddCategoryAsync(factory, "Trending");
        var now = DateTime.UtcNow;
        var history = new List<Guid>();

        for (var index = 0; index < 5; index++)
        {
            history.Add(await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, interest,
                visibility: VideoVisibility.Unlisted, createdAt: now.AddDays(-20)));
        }
        var matched = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, interest, createdAt: now.AddDays(-10));
        var matchedShort = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, interest,
            contentType: VideoContentType.Short, createdAt: now.AddDays(-10));
        var popular = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, trending, createdAt: now.AddMinutes(-1));
        var popularShort = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, trending,
            contentType: VideoContentType.Short, createdAt: now.AddMinutes(-1));

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        foreach (var videoId in history.Take(4).Append(history[0]))
        {
            db.VideoViews.Add(new VideoView { VideoId = videoId, UserId = viewer.UserId, IsQualified = true, QualifiedAt = now });
        }
        db.VideoViews.Add(new VideoView { VideoId = history[4], UserId = viewer.UserId, IsQualified = false });
        await db.SaveChangesAsync();

        var initial = await GetHomeAsync(client, viewer.AccessToken);
        Assert.Equal("Popular", initial.GetProperty("mode").GetString());
        Assert.Equal(popular, ReadHomeItems(initial, "items", "Video")[0].VideoId);
        Assert.Equal(popularShort, ReadHomeItems(initial, "shorts", "Short")[0].VideoId);

        db.VideoViews.Add(new VideoView { VideoId = history[4], UserId = viewer.UserId, IsQualified = true, QualifiedAt = now });
        await db.SaveChangesAsync();

        var personalized = await GetHomeAsync(client, viewer.AccessToken);
        Assert.Equal("Personalized", personalized.GetProperty("mode").GetString());
        Assert.Equal(new[] { matched, popular }, ReadHomeItems(personalized, "items", "Video").Select(item => item.VideoId));
        Assert.Equal(new[] { matchedShort, popularShort }, ReadHomeItems(personalized, "shorts", "Short").Select(item => item.VideoId));
    }

    [Fact]
    public async Task Home_Filters_Both_Content_Types_And_Scopes_Continuation_To_Category()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        var owner = await RegisterAsync(client, "categoryfeedowner");
        var category = await AddCategoryAsync(factory, "Selected");
        var other = await AddCategoryAsync(factory, "Other");
        var empty = await AddCategoryAsync(factory, "Empty");

        var matching = new HashSet<Guid>();
        for (var index = 0; index < 21; index++)
        {
            matching.Add(await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, category,
                createdAt: DateTime.UtcNow.AddDays(-1)));
        }

        var matchingShort = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, category,
            contentType: VideoContentType.Short);
        var otherVideo = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, other,
            createdAt: DateTime.UtcNow.AddSeconds(-1));
        var otherShort = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, other,
            contentType: VideoContentType.Short);
        await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, category, visibility: VideoVisibility.Unlisted);

        var first = await GetHomeAsync(client, query: $"?categoryId={category}");
        var firstVideos = ReadHomeItems(first, "items", "Video");
        Assert.Equal(20, firstVideos.Length);
        Assert.Equal(matchingShort, Assert.Single(ReadHomeItems(first, "shorts", "Short")).VideoId);
        Assert.True(first.GetProperty("hasMore").GetBoolean());

        var continuation = $"?feedSessionId={first.GetProperty("feedSessionId").GetGuid()}&cursor={first.GetProperty("nextCursor").GetString()}";
        var next = await GetHomeAsync(client, query: $"{continuation}&categoryId={category}");
        var nextItem = Assert.Single(ReadHomeItems(next, "items", "Video"));
        Assert.False(next.GetProperty("hasMore").GetBoolean());
        Assert.True(matching.SetEquals(firstVideos.Append(nextItem).Select(item => item.VideoId)));
        Assert.Equal(nextItem, Assert.Single(ReadHomeItems(
            await GetHomeAsync(client, query: $"{continuation}&categoryId={category}"), "items", "Video")));

        using var wrongCategory = await client.GetAsync($"/api/feed/home{continuation}&categoryId={other}");
        Assert.Equal(HttpStatusCode.NotFound, wrongCategory.StatusCode);
        using var missingCategory = await client.GetAsync($"/api/feed/home{continuation}");
        Assert.Equal(HttpStatusCode.NotFound, missingCategory.StatusCode);

        var unfiltered = await GetHomeAsync(client);
        Assert.Contains(ReadHomeItems(unfiltered, "items", "Video"), item => item.VideoId == otherVideo);
        Assert.Contains(ReadHomeItems(unfiltered, "shorts", "Short"), item => item.VideoId == otherShort);

        var emptyCategory = await GetHomeAsync(client, query: $"?categoryId={empty}");
        Assert.Empty(ReadHomeItems(emptyCategory, "items", "Video"));
        Assert.Empty(ReadHomeItems(emptyCategory, "shorts", "Short"));
        Assert.False(emptyCategory.GetProperty("hasMore").GetBoolean());
    }

    private static async Task<JsonElement> GetHomeAsync(HttpClient client, string? accessToken = null, string query = "")
    {
        using var response = await SendAuthorizedAsync(client, HttpMethod.Get, $"/api/feed/home{query}", accessToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
    }

    private static (Guid VideoId, int Position)[] ReadHomeItems(JsonElement body, string section, string contentType) =>
        body.GetProperty(section).EnumerateArray().Select(item =>
        {
            var video = item.GetProperty("video");
            Assert.Equal(contentType, video.GetProperty("contentType").GetString());
            return (video.GetProperty("videoId").GetGuid(), item.GetProperty("position").GetInt32());
        }).ToArray();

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
