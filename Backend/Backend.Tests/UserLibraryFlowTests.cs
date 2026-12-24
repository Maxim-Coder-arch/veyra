using System.Net;
using System.Text.Json;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static Backend.Tests.WatchTestSupport;

namespace Backend.Tests;

public class UserLibraryFlowTests
{
    [Fact]
    public async Task Library_AllEndpointsRequireAuthorization()
    {
        await using var factory = new AuthApiFactory();
        using var client = CreateClient(factory);

        foreach (var url in new[]
                 {
                     "/api/users/me/library/history",
                     "/api/users/me/library/liked",
                     "/api/users/me/library/subscriptions",
                     "/api/users/me/library/commented"
                 })
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(url)).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await SendAuthorizedAsync(client, HttpMethod.Get, url, "not-a-token")).StatusCode);
        }
    }

    [Fact]
    public async Task History_LastVisitPerVideoWithProgress_ExcludesUnavailableAndPaginates()
    {
        await using var factory = new AuthApiFactory();
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "libhistowner", "libhistowner@example.com");
        var viewer = await RegisterAsync(client, "libhistviewer", "libhistviewer@example.com");
        var hiddenAuthor = await RegisterAsync(client, "libhisthidden", "libhisthidden@example.com");
        var categoryId = await CreateCategoryAsync(factory, "Library history category");

        var t0 = new DateTime(2026, 1, 10, 10, 0, 0, DateTimeKind.Utc);

        var vPublic = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId, title: "Public video");
        var vShort = await TestVideoSeeder.SeedVideoAsync(
            factory, owner.UserId, categoryId, title: "Short video", contentType: VideoContentType.Short, durationSeconds: 60);
        var vOwnPrivate = await TestVideoSeeder.SeedVideoAsync(
            factory, viewer.UserId, categoryId, title: "Own private", visibility: VideoVisibility.Private);
        var vPrivateOther = await TestVideoSeeder.SeedVideoAsync(
            factory, owner.UserId, categoryId, title: "Private other", visibility: VideoVisibility.Private);
        var vHidden = await TestVideoSeeder.SeedVideoAsync(factory, hiddenAuthor.UserId, categoryId, title: "Hidden author video");

        // Владелец скрывает профиль — его видео становится недоступным другим.
        var hide = await SendAuthorizedJsonAsync(
            client, HttpMethod.Put, "/api/users/me/privacy", hiddenAuthor.AccessToken, new { isProfilePublic = false });
        Assert.Equal(HttpStatusCode.OK, hide.StatusCode);

        // vPublic смотрели дважды: учитывается последнее посещение и последний прогресс.
        await AddViewAsync(factory, viewer.UserId, vPublic, viewedAt: t0.AddMinutes(12), lastProgressAt: null, watchedSeconds: 10, isCompleted: false);
        await AddViewAsync(factory, viewer.UserId, vPublic, viewedAt: t0.AddMinutes(12), lastProgressAt: t0.AddMinutes(13.5), watchedSeconds: 90, isCompleted: true);
        await AddViewAsync(factory, viewer.UserId, vShort, viewedAt: t0.AddMinutes(11), lastProgressAt: null, watchedSeconds: 30, isCompleted: false);
        await AddViewAsync(factory, viewer.UserId, vOwnPrivate, viewedAt: t0.AddMinutes(10), lastProgressAt: null, watchedSeconds: 30, isCompleted: false);
        await AddViewAsync(factory, viewer.UserId, vPrivateOther, viewedAt: t0.AddMinutes(14), lastProgressAt: null, watchedSeconds: 20, isCompleted: false);
        await AddViewAsync(factory, viewer.UserId, vHidden, viewedAt: t0.AddMinutes(15), lastProgressAt: null, watchedSeconds: 20, isCompleted: false);
        // Чужая история не должна попадать в выборку.
        await AddViewAsync(factory, owner.UserId, vPublic, viewedAt: t0.AddMinutes(20), lastProgressAt: null, watchedSeconds: 60, isCompleted: false);

        var page1 = await GetJsonAsync(client, "/api/users/me/library/history?limit=2", viewer.AccessToken);
        var items1 = page1.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(2, items1.Count);
        Assert.True(page1.GetProperty("hasMore").GetBoolean());
        var nextCursor = page1.GetProperty("nextCursor").GetString();
        Assert.False(string.IsNullOrWhiteSpace(nextCursor));

        // Порядок: от последнего посещения к более раннему, по одной записи на видео.
        Assert.Equal(vPublic, items1[0].GetProperty("video").GetProperty("videoId").GetGuid());
        Assert.Equal(vShort, items1[1].GetProperty("video").GetProperty("videoId").GetGuid());

        var publicItem = items1[0];
        Assert.Equal(t0.AddMinutes(13.5), publicItem.GetProperty("lastViewedAt").GetDateTime());
        Assert.Equal(90, publicItem.GetProperty("watchedSeconds").GetInt32());
        Assert.Equal(75d, publicItem.GetProperty("progressPercent").GetDouble());
        Assert.True(publicItem.GetProperty("isCompleted").GetBoolean());

        var publicCard = publicItem.GetProperty("video");
        Assert.Equal("Public video", publicCard.GetProperty("title").GetString());
        Assert.Equal("Video", publicCard.GetProperty("contentType").GetString());
        Assert.Equal(120, publicCard.GetProperty("durationSeconds").GetInt32());
        Assert.Equal("libhistowner", publicCard.GetProperty("channelSlug").GetString());

        var shortItem = items1[1];
        Assert.Equal("Short", shortItem.GetProperty("video").GetProperty("contentType").GetString());
        Assert.Equal(50d, shortItem.GetProperty("progressPercent").GetDouble());
        Assert.False(shortItem.GetProperty("isCompleted").GetBoolean());

        var page2 = await GetJsonAsync(
            client,
            $"/api/users/me/library/history?limit=2&cursor={Uri.EscapeDataString(nextCursor!)}",
            viewer.AccessToken);
        var items2 = page2.GetProperty("items").EnumerateArray().ToList();
        Assert.Single(items2);
        Assert.Equal(vOwnPrivate, items2[0].GetProperty("video").GetProperty("videoId").GetGuid());
        Assert.False(page2.GetProperty("hasMore").GetBoolean());
        Assert.Equal(JsonValueKind.Null, page2.GetProperty("nextCursor").ValueKind);

        // Приватное чужое видео и видео скрытого автора не попадают в историю.
        var all = await GetJsonAsync(client, "/api/users/me/library/history", viewer.AccessToken);
        var allIds = all.GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("video").GetProperty("videoId").GetGuid())
            .ToList();
        Assert.Equal(new[] { vPublic, vShort, vOwnPrivate }, allIds);

        // Некорректный курсор — 400.
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAuthorizedAsync(
            client, HttpMethod.Get, "/api/users/me/library/history?cursor=broken", viewer.AccessToken)).StatusCode);

        // У пользователя без истории — пустая страница.
        var empty = await GetJsonAsync(client, "/api/users/me/library/history", hiddenAuthor.AccessToken);
        Assert.Empty(empty.GetProperty("items").EnumerateArray());
        Assert.False(empty.GetProperty("hasMore").GetBoolean());
    }

    [Fact]
    public async Task Liked_OnlyLikesOrderedByReactionDate_ExcludesUnavailableAndPaginates()
    {
        await using var factory = new AuthApiFactory();
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "liblikeowner", "liblikeowner@example.com");
        var viewer = await RegisterAsync(client, "liblikeviewer", "liblikeviewer@example.com");
        var other = await RegisterAsync(client, "liblikeother", "liblikeother@example.com");
        var hiddenAuthor = await RegisterAsync(client, "liblikehidden", "liblikehidden@example.com");
        var categoryId = await CreateCategoryAsync(factory, "Library liked category");

        var t0 = new DateTime(2026, 1, 10, 10, 0, 0, DateTimeKind.Utc);

        var vFirst = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId, title: "First liked");
        var vShort = await TestVideoSeeder.SeedVideoAsync(
            factory, owner.UserId, categoryId, title: "Liked short", contentType: VideoContentType.Short);
        var vDisliked = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId, title: "Disliked");
        var vPrivateOther = await TestVideoSeeder.SeedVideoAsync(
            factory, owner.UserId, categoryId, title: "Private liked", visibility: VideoVisibility.Private);
        var vHidden = await TestVideoSeeder.SeedVideoAsync(factory, hiddenAuthor.UserId, categoryId, title: "Hidden liked");

        var hide = await SendAuthorizedJsonAsync(
            client, HttpMethod.Put, "/api/users/me/privacy", hiddenAuthor.AccessToken, new { isProfilePublic = false });
        Assert.Equal(HttpStatusCode.OK, hide.StatusCode);

        await AddReactionAsync(factory, viewer.UserId, vFirst, isLike: true, createdAt: t0.AddMinutes(10));
        await AddReactionAsync(factory, viewer.UserId, vShort, isLike: true, createdAt: t0.AddMinutes(12));
        await AddReactionAsync(factory, viewer.UserId, vDisliked, isLike: false, createdAt: t0.AddMinutes(13));
        await AddReactionAsync(factory, viewer.UserId, vPrivateOther, isLike: true, createdAt: t0.AddMinutes(14));
        await AddReactionAsync(factory, viewer.UserId, vHidden, isLike: true, createdAt: t0.AddMinutes(15));
        // Чужая реакция увеличивает счётчик лайков, но не попадает в список пользователя.
        await AddReactionAsync(factory, other.UserId, vFirst, isLike: true, createdAt: t0.AddMinutes(16));

        var page1 = await GetJsonAsync(client, "/api/users/me/library/liked?limit=1", viewer.AccessToken);
        var items1 = page1.GetProperty("items").EnumerateArray().ToList();
        Assert.Single(items1);
        Assert.True(page1.GetProperty("hasMore").GetBoolean());
        var nextCursor = page1.GetProperty("nextCursor").GetString();
        Assert.False(string.IsNullOrWhiteSpace(nextCursor));
        Assert.Equal(vShort, items1[0].GetProperty("video").GetProperty("videoId").GetGuid());
        Assert.Equal(t0.AddMinutes(12), items1[0].GetProperty("likedAt").GetDateTime());
        Assert.Equal("Short", items1[0].GetProperty("video").GetProperty("contentType").GetString());

        var page2 = await GetJsonAsync(
            client,
            $"/api/users/me/library/liked?limit=1&cursor={Uri.EscapeDataString(nextCursor!)}",
            viewer.AccessToken);
        var items2 = page2.GetProperty("items").EnumerateArray().ToList();
        Assert.Single(items2);
        Assert.Equal(vFirst, items2[0].GetProperty("video").GetProperty("videoId").GetGuid());
        Assert.Equal(t0.AddMinutes(10), items2[0].GetProperty("likedAt").GetDateTime());
        Assert.Equal(2, items2[0].GetProperty("video").GetProperty("likesCount").GetInt32());
        Assert.False(page2.GetProperty("hasMore").GetBoolean());

        // Дизлайк, приватное чужое видео и видео скрытого автора отсутствуют.
        var all = await GetJsonAsync(client, "/api/users/me/library/liked", viewer.AccessToken);
        var allIds = all.GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("video").GetProperty("videoId").GetGuid())
            .ToList();
        Assert.Equal(new[] { vShort, vFirst }, allIds);

        Assert.Equal(HttpStatusCode.BadRequest, (await SendAuthorizedAsync(
            client, HttpMethod.Get, "/api/users/me/library/liked?cursor=broken", viewer.AccessToken)).StatusCode);
    }

    [Fact]
    public async Task Subscriptions_OrderedBySubscribedAt_WithChannelCardData()
    {
        await using var factory = new AuthApiFactory();
        using var client = CreateClient(factory);

        var owner1 = await RegisterAsync(client, "libsubowner1", "libsubowner1@example.com");
        var owner2 = await RegisterAsync(client, "libsubowner2", "libsubowner2@example.com");
        var hiddenOwner = await RegisterAsync(client, "libsubhidden", "libsubhidden@example.com");
        var viewer = await RegisterAsync(client, "libsubviewer", "libsubviewer@example.com");
        var other = await RegisterAsync(client, "libsubother", "libsubother@example.com");
        var categoryId = await CreateCategoryAsync(factory, "Library subscriptions category");

        var t0 = new DateTime(2026, 1, 10, 10, 0, 0, DateTimeKind.Utc);

        var channel1 = await GetChannelIdAsync(client, owner1.AccessToken);
        var channel2 = await GetChannelIdAsync(client, owner2.AccessToken);
        var hiddenChannel = await GetChannelIdAsync(client, hiddenOwner.AccessToken);

        // Видео второго канала: 2 обычных и 1 Short опубликованы, приватное и обрабатываемое не считаются.
        await TestVideoSeeder.SeedVideoAsync(factory, owner2.UserId, categoryId, title: "Channel2 video 1");
        await TestVideoSeeder.SeedVideoAsync(factory, owner2.UserId, categoryId, title: "Channel2 video 2");
        await TestVideoSeeder.SeedVideoAsync(
            factory, owner2.UserId, categoryId, title: "Channel2 short", contentType: VideoContentType.Short);
        await TestVideoSeeder.SeedVideoAsync(
            factory, owner2.UserId, categoryId, title: "Channel2 private", visibility: VideoVisibility.Private);
        await TestVideoSeeder.SeedVideoAsync(
            factory, owner2.UserId, categoryId, title: "Channel2 processing", status: VideoStatus.Processing);

        await AddSubscriptionAsync(factory, viewer.UserId, channel1, t0.AddMinutes(10));
        await AddSubscriptionAsync(factory, viewer.UserId, channel2, t0.AddMinutes(12));
        await AddSubscriptionAsync(factory, viewer.UserId, hiddenChannel, t0.AddMinutes(14));
        await AddSubscriptionAsync(factory, other.UserId, channel2, t0.AddMinutes(15));
        await AddSubscriptionAsync(factory, other.UserId, channel1, t0.AddMinutes(16));

        var hide = await SendAuthorizedJsonAsync(
            client, HttpMethod.Put, "/api/users/me/privacy", hiddenOwner.AccessToken, new { isProfilePublic = false });
        Assert.Equal(HttpStatusCode.OK, hide.StatusCode);

        var page1 = await GetJsonAsync(client, "/api/users/me/library/subscriptions?limit=1", viewer.AccessToken);
        var items1 = page1.GetProperty("items").EnumerateArray().ToList();
        Assert.Single(items1);
        Assert.True(page1.GetProperty("hasMore").GetBoolean());
        var nextCursor = page1.GetProperty("nextCursor").GetString();
        Assert.False(string.IsNullOrWhiteSpace(nextCursor));

        var second = items1[0];
        Assert.Equal(channel2, second.GetProperty("channelId").GetGuid());
        Assert.Equal("libsubowner2", second.GetProperty("channelName").GetString());
        Assert.Equal("libsubowner2", second.GetProperty("channelSlug").GetString());
        Assert.Equal(2, second.GetProperty("subscribersCount").GetInt32());
        Assert.Equal(3, second.GetProperty("videosCount").GetInt32());
        Assert.Equal(t0.AddMinutes(12), second.GetProperty("subscribedAt").GetDateTime());

        var page2 = await GetJsonAsync(
            client,
            $"/api/users/me/library/subscriptions?limit=1&cursor={Uri.EscapeDataString(nextCursor!)}",
            viewer.AccessToken);
        var items2 = page2.GetProperty("items").EnumerateArray().ToList();
        Assert.Single(items2);
        Assert.Equal(channel1, items2[0].GetProperty("channelId").GetGuid());
        Assert.Equal(2, items2[0].GetProperty("subscribersCount").GetInt32());
        Assert.Equal(0, items2[0].GetProperty("videosCount").GetInt32());
        Assert.False(page2.GetProperty("hasMore").GetBoolean());

        // Канал скрытого профиля не показывается, как и чужие подписки.
        var all = await GetJsonAsync(client, "/api/users/me/library/subscriptions", viewer.AccessToken);
        var allIds = all.GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("channelId").GetGuid())
            .ToList();
        Assert.Equal(new[] { channel2, channel1 }, allIds);

        Assert.Equal(HttpStatusCode.BadRequest, (await SendAuthorizedAsync(
            client, HttpMethod.Get, "/api/users/me/library/subscriptions?cursor=broken", viewer.AccessToken)).StatusCode);
    }

    [Fact]
    public async Task Commented_DeduplicatesByVideo_UsesLastCommentDate_IncludesRepliesAndSkipsDeleted()
    {
        await using var factory = new AuthApiFactory();
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "libcomowner", "libcomowner@example.com");
        var viewer = await RegisterAsync(client, "libcomviewer", "libcomviewer@example.com");
        var other = await RegisterAsync(client, "libcomother", "libcomother@example.com");
        var categoryId = await CreateCategoryAsync(factory, "Library commented category");

        var t0 = DateTime.UtcNow.AddHours(-5);

        var vFirst = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId, title: "Commented first");
        var vSecond = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId, title: "Commented second");
        var vDeleted = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId, title: "Commented then deleted");
        var vPrivateOther = await TestVideoSeeder.SeedVideoAsync(
            factory, owner.UserId, categoryId, title: "Private commented", visibility: VideoVisibility.Private);

        // Комментарий владельца, на который пользователь ответит через API.
        var ownerCommentId = await AddCommentAsync(
            factory, owner.UserId, vFirst, "Owner comment", createdAt: t0.AddMinutes(1));

        await AddCommentAsync(factory, viewer.UserId, vFirst, "Viewer root comment", createdAt: t0.AddMinutes(10));
        await AddCommentAsync(factory, viewer.UserId, vSecond, "Viewer second comment", createdAt: t0.AddMinutes(11));

        // Ответ другому пользователю под тем же видео — тоже учитывается.
        var replyId = await CreateReplyAsync(client, viewer.AccessToken, ownerCommentId, "Viewer reply");
        DateTime replyCreatedAt;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            replyCreatedAt = (await db.Comments.AsNoTracking().SingleAsync(c => c.Id == replyId)).CreatedAt;
        }

        // Комментарий, который пользователь потом удалил, не считается.
        var deletedCommentId = await CreateCommentAsync(client, viewer.AccessToken, vDeleted, "To be deleted");
        Assert.Equal(HttpStatusCode.OK, (await SendAuthorizedAsync(
            client, HttpMethod.Delete, $"/api/comments/{deletedCommentId}", viewer.AccessToken)).StatusCode);

        // Комментарий под недоступным приватным видео не попадает в выборку.
        await AddCommentAsync(factory, viewer.UserId, vPrivateOther, "Private comment", createdAt: t0.AddMinutes(14));

        // Чужие комментарии не влияют на дату последнего комментария пользователя.
        await AddCommentAsync(factory, other.UserId, vFirst, "Other comment", createdAt: t0.AddMinutes(30));

        var page1 = await GetJsonAsync(client, "/api/users/me/library/commented?limit=1", viewer.AccessToken);
        var items1 = page1.GetProperty("items").EnumerateArray().ToList();
        Assert.Single(items1);
        Assert.True(page1.GetProperty("hasMore").GetBoolean());
        var nextCursor = page1.GetProperty("nextCursor").GetString();
        Assert.False(string.IsNullOrWhiteSpace(nextCursor));

        Assert.Equal(vFirst, items1[0].GetProperty("video").GetProperty("videoId").GetGuid());
        Assert.Equal(2, items1[0].GetProperty("userCommentsCount").GetInt32());
        Assert.Equal(replyCreatedAt, items1[0].GetProperty("lastCommentedAt").GetDateTime());

        var page2 = await GetJsonAsync(
            client,
            $"/api/users/me/library/commented?limit=1&cursor={Uri.EscapeDataString(nextCursor!)}",
            viewer.AccessToken);
        var items2 = page2.GetProperty("items").EnumerateArray().ToList();
        Assert.Single(items2);
        Assert.Equal(vSecond, items2[0].GetProperty("video").GetProperty("videoId").GetGuid());
        Assert.Equal(1, items2[0].GetProperty("userCommentsCount").GetInt32());
        Assert.Equal(t0.AddMinutes(11), items2[0].GetProperty("lastCommentedAt").GetDateTime());
        Assert.False(page2.GetProperty("hasMore").GetBoolean());

        // Удалённое видео-комментарий и приватное видео отсутствуют, дублей нет.
        var all = await GetJsonAsync(client, "/api/users/me/library/commented", viewer.AccessToken);
        var allIds = all.GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("video").GetProperty("videoId").GetGuid())
            .ToList();
        Assert.Equal(new[] { vFirst, vSecond }, allIds);

        Assert.Equal(HttpStatusCode.BadRequest, (await SendAuthorizedAsync(
            client, HttpMethod.Get, "/api/users/me/library/commented?cursor=broken", viewer.AccessToken)).StatusCode);
    }

    private static async Task AddViewAsync(
        WebApplicationFactory<Program> factory,
        Guid userId,
        Guid videoId,
        DateTime viewedAt,
        DateTime? lastProgressAt,
        int watchedSeconds,
        bool isCompleted)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.VideoViews.Add(new VideoView
        {
            Id = Guid.NewGuid(),
            VideoId = videoId,
            UserId = userId,
            ViewedAt = viewedAt,
            LastProgressAt = lastProgressAt,
            WatchedSeconds = watchedSeconds,
            IsCompleted = isCompleted
        });
        await db.SaveChangesAsync();
    }

    private static async Task AddReactionAsync(
        WebApplicationFactory<Program> factory,
        Guid userId,
        Guid videoId,
        bool isLike,
        DateTime createdAt)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.VideoReactions.Add(new VideoReaction
        {
            Id = Guid.NewGuid(),
            VideoId = videoId,
            UserId = userId,
            IsLike = isLike,
            CreatedAt = createdAt
        });
        await db.SaveChangesAsync();
    }

    private static async Task AddSubscriptionAsync(
        WebApplicationFactory<Program> factory,
        Guid userId,
        Guid channelId,
        DateTime createdAt)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.ChannelSubscriptions.Add(new ChannelSubscription
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            ChannelId = channelId,
            CreatedAt = createdAt
        });
        await db.SaveChangesAsync();
    }
}
