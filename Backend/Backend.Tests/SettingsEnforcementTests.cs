using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Notifications;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Backend.Tests;

public partial class SettingsFlowTests
{
    [Fact]
    public async Task Privacy_GatesPublicLibraryAndReactionReadsWithoutChangingOwnerAccess()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();
        var owner = await RegisterAsync(client, "privacy-reader", "privacy-reader@example.test");
        var other = await RegisterAsync(client, "privacy-creator", "privacy-creator@example.test");
        var channel = await GetChannelIdAsync(client, other.AccessToken);
        var category = await SeedSettingsCategoryAsync(factory);
        var publicVideo = await TestVideoSeeder.SeedVideoAsync(factory, other.UserId, category);
        var unlisted = await TestVideoSeeder.SeedVideoAsync(factory, other.UserId, category, visibility: VideoVisibility.Unlisted);
        var privateVideo = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, category, visibility: VideoVisibility.Private);
        var reactionId = Guid.NewGuid();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.ChannelSubscriptions.Add(new ChannelSubscription { UserId = owner.UserId, ChannelId = channel });
            db.VideoReactions.Add(new VideoReaction { Id = reactionId, UserId = owner.UserId, VideoId = publicVideo, IsLike = true });
            db.VideoReactions.Add(new VideoReaction { UserId = owner.UserId, VideoId = unlisted, IsLike = true });
            db.VideoReactions.Add(new VideoReaction { UserId = owner.UserId, VideoId = privateVideo, IsLike = true });
            db.VideoViews.AddRange(new[] { publicVideo, unlisted, privateVideo }.Select(id =>
                new VideoView { VideoId = id, UserId = owner.UserId, WatchedSeconds = 12 }));
            await db.SaveChangesAsync();
        }

        string library = $"/api/users/{owner.UserId}/library";
        string reaction = $"/api/videoreaction/{reactionId}";
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"{library}/history")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"{library}/liked")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(reaction)).StatusCode);
        Assert.Empty((await ReadSettingsJsonAsync(await client.GetAsync($"/api/videoreaction/video/{publicVideo}"))).EnumerateArray());
        Assert.Empty((await ReadSettingsJsonAsync(await client.GetAsync("/api/videoreaction"))).EnumerateArray());
        Assert.Single((await ReadSettingsJsonAsync(await client.GetAsync($"{library}/subscriptions"))).GetProperty("items").EnumerateArray());

        await UpdateSettingsAsync(client, owner.AccessToken, "privacy", new
        {
            isLikedVideosPublic = true, isWatchHistoryPublic = true, isSubscriptionsPublic = false
        });
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"{library}/subscriptions")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(reaction)).StatusCode);
        foreach (var section in new[] { "history", "liked" })
        {
            var result = await ReadSettingsJsonAsync(await client.GetAsync($"{library}/{section}"));
            var item = Assert.Single(result.GetProperty("items").EnumerateArray());
            Assert.Equal(publicVideo, item.GetProperty("video").GetProperty("videoId").GetGuid());
            Assert.False(item.TryGetProperty("watchedSeconds", out _));
            var own = await ReadSettingsJsonAsync(await SendAuthorizedAsync(client, HttpMethod.Get,
                $"/api/users/me/library/{section}", owner.AccessToken));
            Assert.Equal(3, own.GetProperty("items").GetArrayLength());
        }

        await UpdateSettingsAsync(client, owner.AccessToken, "privacy", new { isProfilePublic = false });
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(reaction)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"{library}/history")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAuthorizedAsync(client, HttpMethod.Get, reaction, owner.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAuthorizedAsync(client, HttpMethod.Get, $"{library}/liked", owner.AccessToken)).StatusCode);
    }

    [Fact]
    public async Task Privacy_DiscoverabilityFiltersDiscoveryAndKeepsDirectPublicRoutes()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();
        var owner = await RegisterAsync(client, "discover-owner", "discover-owner@example.test");
        var other = await RegisterAsync(client, "discover-other", "discover-other@example.test");
        var channelId = await GetChannelIdAsync(client, owner.AccessToken);
        var category = await SeedSettingsCategoryAsync(factory);
        var videoId = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, category);
        var relatedTo = await TestVideoSeeder.SeedVideoAsync(factory, other.UserId, category);
        await UpdateSettingsAsync(client, owner.AccessToken, "privacy", new { isDiscoverable = false });

        var all = await ReadSettingsJsonAsync(await client.GetAsync("/api/videos"));
        Assert.DoesNotContain(all.GetProperty("items").EnumerateArray(),
            item => item.GetProperty("video").GetProperty("videoId").GetGuid() == videoId);
        var home = await ReadSettingsJsonAsync(await client.GetAsync("/api/feed/home"));
        Assert.DoesNotContain(home.GetProperty("items").EnumerateArray(),
            item => item.GetProperty("video").GetProperty("videoId").GetGuid() == videoId);
        var related = await ReadSettingsJsonAsync(await client.GetAsync($"/api/videos/{relatedTo}/related"));
        Assert.Empty(related.GetProperty("items").EnumerateArray());
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/videos/{videoId}")).StatusCode);
        var byChannel = await ReadSettingsJsonAsync(await client.GetAsync($"/api/videos?channelId={channelId}"));
        Assert.Single(byChannel.GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task Preferences_PlaybackUsesSavedOptionsAndAnAvailableInitialVariant()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();
        var user = await RegisterAsync(client, "settings-player", "settings-player@example.test");
        var category = await SeedSettingsCategoryAsync(factory);
        var video = await TestVideoSeeder.SeedVideoAsync(factory, user.UserId, category);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.VideoVariants.AddRange(
                new VideoVariant { VideoId = video, Format = VideoVariantFormat.Hls, Width = 1280, Height = 720, FileKey = "720" },
                new VideoVariant { VideoId = video, Format = VideoVariantFormat.Hls, Width = 854, Height = 480, FileKey = "480" });
            await db.SaveChangesAsync();
        }

        await UpdateSettingsAsync(client, user.AccessToken, "preferences", new
        {
            defaultVideoQuality = "1080p", defaultSubtitlesEnabled = true, autoplayNextVideo = false
        });
        var path = $"/api/videos/{video}/playback-sessions";
        var playback = await ReadSettingsJsonAsync(await SendAuthorizedJsonAsync(client, HttpMethod.Post, path, user.AccessToken, new { }));
        var preferences = playback.GetProperty("preferences");
        Assert.Equal("ru", preferences.GetProperty("language").GetString());
        Assert.Equal("1080p", preferences.GetProperty("defaultVideoQuality").GetString());
        Assert.Equal(720, preferences.GetProperty("initialVariantHeight").GetInt32());
        Assert.True(preferences.GetProperty("defaultSubtitlesEnabled").GetBoolean());
        Assert.False(preferences.GetProperty("autoplayNextVideo").GetBoolean());
        var guest = await ReadSettingsJsonAsync(await client.PostAsJsonAsync(path, new { }));
        Assert.Equal("auto", guest.GetProperty("preferences").GetProperty("defaultVideoQuality").GetString());
        Assert.Equal(JsonValueKind.Null, guest.GetProperty("preferences").GetProperty("initialVariantHeight").ValueKind);
    }

    [Fact]
    public async Task Notifications_InboxUsesEventPreferencesAndIsolatesRecipientOperations()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();
        var owner = await RegisterAsync(client, "notification-owner", "notification-owner@example.test");
        var viewer = await RegisterAsync(client, "notification-viewer", "notification-viewer@example.test");
        var channelId = await GetChannelIdAsync(client, owner.AccessToken);
        var category = await SeedSettingsCategoryAsync(factory);
        var video = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, category);
        var subscription = $"/api/channels/{channelId}/subscription";
        const string inbox = "/api/users/me/notifications";
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(inbox)).StatusCode);

        Assert.True((await SendAuthorizedAsync(client, HttpMethod.Post, subscription, viewer.AccessToken)).IsSuccessStatusCode);
        Assert.True((await SendAuthorizedAsync(client, HttpMethod.Post, subscription, viewer.AccessToken)).IsSuccessStatusCode);
        var parent = await ReadSettingsJsonAsync(await SendAuthorizedJsonAsync(client, HttpMethod.Post,
            $"/api/videos/{video}/comments", owner.AccessToken, new { text = "Первый комментарий" }));
        var parentId = parent.GetProperty("id").GetGuid();
        Assert.True((await SendAuthorizedJsonAsync(client, HttpMethod.Post, $"/api/comments/{parentId}/replies",
            viewer.AccessToken, new { text = "@notification-owner ответ" })).IsSuccessStatusCode);
        Assert.True((await SendAuthorizedJsonAsync(client, HttpMethod.Post, $"/api/videos/{video}/comments",
            viewer.AccessToken, new { text = "Всем привет, @notification-owner!" })).IsSuccessStatusCode);
        await UpdateSettingsAsync(client, owner.AccessToken, "notifications/settings", new { commentReplies = false, mentions = false });
        Assert.True((await SendAuthorizedJsonAsync(client, HttpMethod.Post, $"/api/comments/{parentId}/replies",
            viewer.AccessToken, new { text = "@notification-owner второй ответ" })).IsSuccessStatusCode);

        var unread = await ReadSettingsJsonAsync(await SendAuthorizedAsync(client, HttpMethod.Get, inbox + "/unread-count", owner.AccessToken));
        Assert.Equal(3, unread.GetProperty("count").GetInt32());
        var page = await ReadSettingsJsonAsync(await SendAuthorizedAsync(client, HttpMethod.Get, inbox + "?limit=1", owner.AccessToken));
        var entry = Assert.Single(page.GetProperty("items").EnumerateArray());
        var id = entry.GetProperty("id").GetGuid();
        var cursor = Uri.EscapeDataString(page.GetProperty("nextCursor").GetString()!);
        var next = await ReadSettingsJsonAsync(await SendAuthorizedAsync(client, HttpMethod.Get, $"{inbox}?cursor={cursor}", owner.AccessToken));
        Assert.Equal(2, next.GetProperty("items").GetArrayLength());
        Assert.Equal(new[] { "CommentReply", "Mention", "NewSubscriber" },
            next.GetProperty("items").EnumerateArray().Append(entry).Select(item => item.GetProperty("kind").GetString()).Order());
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAuthorizedAsync(client, HttpMethod.Get, inbox + "?cursor=!", owner.AccessToken)).StatusCode);

        var stranger = await ReadSettingsJsonAsync(await SendAuthorizedJsonAsync(client, HttpMethod.Put,
            inbox + "/read", viewer.AccessToken, new { ids = new[] { id } }));
        Assert.Equal(0, stranger.GetProperty("updated").GetInt32());
        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedAsync(client, HttpMethod.Delete, $"{inbox}/{id}", viewer.AccessToken)).StatusCode);

        var one = await ReadSettingsJsonAsync(await SendAuthorizedJsonAsync(client, HttpMethod.Put,
            inbox + "/read", owner.AccessToken, new { ids = new[] { id } }));
        Assert.Equal(1, one.GetProperty("updated").GetInt32());
        var remaining = await ReadSettingsJsonAsync(await SendAuthorizedAsync(client, HttpMethod.Put, inbox + "/read-all", owner.AccessToken));
        Assert.Equal(2, remaining.GetProperty("updated").GetInt32());
        Assert.Equal(HttpStatusCode.NoContent, (await SendAuthorizedAsync(client, HttpMethod.Delete, $"{inbox}/{id}", owner.AccessToken)).StatusCode);
    }

    [Fact]
    public async Task Notifications_EmailOnlyRetriesWithoutCreatingInboxItemsAndHonorsOptOut()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();
        var owner = await RegisterAsync(client, "mail-owner", "mail-owner@example.test");
        var viewer = await RegisterAsync(client, "mail-viewer", "mail-viewer@example.test");
        var channel = await GetChannelIdAsync(client, owner.AccessToken);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            (await db.User.SingleAsync(user => user.Id == owner.UserId)).IsEmailVerified = true;
            await db.SaveChangesAsync();
        }
        await UpdateSettingsAsync(client, owner.AccessToken, "notifications/settings", new
        {
            inAppNotifications = false, emailNotifications = true
        });
        var subscribed = await SendAuthorizedAsync(client, HttpMethod.Post, $"/api/channels/{channel}/subscription", viewer.AccessToken);
        Assert.Equal(HttpStatusCode.OK, subscribed.StatusCode);
        var unread = await ReadSettingsJsonAsync(await SendAuthorizedAsync(client, HttpMethod.Get,
            "/api/users/me/notifications/unread-count", owner.AccessToken));
        Assert.Equal(0, unread.GetProperty("count").GetInt32());

        factory.EmailSender.ShouldSucceed = false;
        await DispatchSettingsMailAsync(factory);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var pending = await db.UserNotifications.SingleAsync();
            Assert.Equal(1, pending.EmailAttempts);
            Assert.True(pending.EmailDueAt > DateTime.UtcNow);
            pending.EmailDueAt = DateTime.UtcNow.AddSeconds(-1);
            await db.SaveChangesAsync();
        }

        factory.EmailSender.ShouldSucceed = true;
        await DispatchSettingsMailAsync(factory);
        await DispatchSettingsMailAsync(factory);
        var sent = Assert.Single(factory.EmailSender.Sent);
        Assert.Equal("mail-owner@example.test", sent.To);
        Assert.Equal("Новый подписчик", sent.Subject);

        Assert.True((await SendAuthorizedAsync(client, HttpMethod.Delete, $"/api/channels/{channel}/subscription", viewer.AccessToken)).IsSuccessStatusCode);
        Assert.True((await SendAuthorizedAsync(client, HttpMethod.Post, $"/api/channels/{channel}/subscription", viewer.AccessToken)).IsSuccessStatusCode);
        await UpdateSettingsAsync(client, owner.AccessToken, "notifications/settings", new { emailNotifications = false });
        await DispatchSettingsMailAsync(factory);
        Assert.Single(factory.EmailSender.Sent);
    }

    [Fact]
    public async Task Notifications_PublicationAndAccountChangesUseTheirOwnSettings()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();
        var creator = await RegisterAsync(client, "publish-creator", "publish-creator@example.test");
        var watcher = await RegisterAsync(client, "publish-watcher", "publish-watcher@example.test");
        var channel = await GetChannelIdAsync(client, creator.AccessToken);
        Assert.True((await SendAuthorizedAsync(client, HttpMethod.Post, $"/api/channels/{channel}/subscription", watcher.AccessToken)).IsSuccessStatusCode);
        var category = await SeedSettingsCategoryAsync(factory);
        var video = await TestVideoSeeder.SeedVideoAsync(factory, creator.UserId, category, visibility: VideoVisibility.Private);
        foreach (var visibility in new[] { "Unlisted", "Public", "Private", "Public" })
        {
            Assert.True((await SendAuthorizedJsonAsync(client, HttpMethod.Put, $"/api/videos/my/{video}",
                creator.AccessToken, new { title = "Публикация", description = "Описание", categoryId = category, visibility })).IsSuccessStatusCode);
        }
        Assert.True((await SendAuthorizedJsonAsync(client, HttpMethod.Put, "/api/users/me/account/password",
            watcher.AccessToken, new { currentPassword = Password, newPassword = "ChangedPass123456" })).IsSuccessStatusCode);
        var inbox = await ReadSettingsJsonAsync(await SendAuthorizedAsync(client, HttpMethod.Get,
            "/api/users/me/notifications", watcher.AccessToken));
        Assert.Equal(new[] { "NewVideo", "PasswordChanged" },
            inbox.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("kind").GetString()).Order());

        await UpdateSettingsAsync(client, watcher.AccessToken, "notifications/settings", new { systemNotifications = false });
        Assert.True((await SendAuthorizedJsonAsync(client, HttpMethod.Put, "/api/users/me/account/password",
            watcher.AccessToken, new { currentPassword = "ChangedPass123456", newPassword = "OtherPass123456" })).IsSuccessStatusCode);
        await UpdateSettingsAsync(client, creator.AccessToken, "privacy", new { isProfilePublic = false });
        var after = await ReadSettingsJsonAsync(await SendAuthorizedAsync(client, HttpMethod.Get,
            "/api/users/me/notifications", watcher.AccessToken));
        Assert.Equal("PasswordChanged", Assert.Single(after.GetProperty("items").EnumerateArray()).GetProperty("kind").GetString());
    }

    private static async Task<Guid> SeedSettingsCategoryAsync(AuthApiFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var category = new Category { Id = Guid.NewGuid(), Name = "Settings tests" };
        db.Categories.Add(category);
        await db.SaveChangesAsync();
        return category.Id;
    }

    private static async Task<JsonElement> ReadSettingsJsonAsync(HttpResponseMessage response)
    {
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
    }

    private static async Task UpdateSettingsAsync(HttpClient client, string accessToken, string section, object body) =>
        Assert.True((await SendAuthorizedJsonAsync(client, HttpMethod.Put, $"/api/users/me/{section}", accessToken, body)).IsSuccessStatusCode);

    private static async Task DispatchSettingsMailAsync(AuthApiFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<NotificationEmailDispatcher>().DeliverDueAsync(default);
    }
}
