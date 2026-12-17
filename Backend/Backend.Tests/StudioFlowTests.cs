using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using Xunit;

namespace Backend.Tests;

public class StudioFlowTests
{
    private const string Password = "StrongPassword123456";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task Channel_Me_GetUpdate_ValidationAndSlugConflict()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = false
        });

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/channel/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PutAsJsonAsync("/api/channel/me", new
        {
            name = "X",
            slug = "x-slug"
        })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/channel/me/stats")).StatusCode);

        var first = await RegisterAsync(client, "channel1", "channel1@example.com", "Channel One");
        var second = await RegisterAsync(client, "channel2", "channel2@example.com");

        var meResponse = await SendAuthorizedAsync(client, HttpMethod.Get, "/api/channel/me", first.AccessToken);
        Assert.Equal(HttpStatusCode.OK, meResponse.StatusCode);
        var me = await meResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal("Channel One", me.GetProperty("name").GetString());
        Assert.Equal("channel1", me.GetProperty("slug").GetString());
        Assert.Equal(JsonValueKind.Null, me.GetProperty("description").ValueKind);
        Assert.Equal(JsonValueKind.Null, me.GetProperty("avatarUrl").ValueKind);
        Assert.Equal(JsonValueKind.Null, me.GetProperty("bannerUrl").ValueKind);
        Assert.Equal(first.UserId, me.GetProperty("userId").GetGuid());

        var updateResponse = await SendAuthorizedJsonAsync(client, HttpMethod.Put, "/api/channel/me", first.AccessToken, new
        {
            name = "  My Studio  ",
            slug = "My-Studio",
            description = "  About my studio  "
        });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await updateResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal("My Studio", updated.GetProperty("name").GetString());
        Assert.Equal("my-studio", updated.GetProperty("slug").GetString());
        Assert.Equal("About my studio", updated.GetProperty("description").GetString());

        var longDescription = await SendAuthorizedJsonAsync(client, HttpMethod.Put, "/api/channel/me", first.AccessToken, new
        {
            name = "My Studio",
            slug = "my-studio",
            description = new string('d', 1001)
        });
        Assert.Equal(HttpStatusCode.BadRequest, longDescription.StatusCode);

        var clearDescription = await SendAuthorizedJsonAsync(client, HttpMethod.Put, "/api/channel/me", first.AccessToken, new
        {
            name = "My Studio",
            slug = "my-studio",
            description = "   "
        });
        Assert.Equal(HttpStatusCode.OK, clearDescription.StatusCode);
        var cleared = await clearDescription.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal(JsonValueKind.Null, cleared.GetProperty("description").ValueKind);

        var restoreDescription = await SendAuthorizedJsonAsync(client, HttpMethod.Put, "/api/channel/me", first.AccessToken, new
        {
            name = "My Studio",
            slug = "my-studio",
            description = "Channel description"
        });
        Assert.Equal(HttpStatusCode.OK, restoreDescription.StatusCode);

        var emptyName = await SendAuthorizedJsonAsync(client, HttpMethod.Put, "/api/channel/me", first.AccessToken, new
        {
            name = "   ",
            slug = "valid-slug"
        });
        Assert.Equal(HttpStatusCode.BadRequest, emptyName.StatusCode);

        var longName = await SendAuthorizedJsonAsync(client, HttpMethod.Put, "/api/channel/me", first.AccessToken, new
        {
            name = new string('a', 101),
            slug = "valid-slug"
        });
        Assert.Equal(HttpStatusCode.BadRequest, longName.StatusCode);

        var shortSlug = await SendAuthorizedJsonAsync(client, HttpMethod.Put, "/api/channel/me", first.AccessToken, new
        {
            name = "Name",
            slug = "ab"
        });
        Assert.Equal(HttpStatusCode.BadRequest, shortSlug.StatusCode);

        var badSlug = await SendAuthorizedJsonAsync(client, HttpMethod.Put, "/api/channel/me", first.AccessToken, new
        {
            name = "Name",
            slug = "Bad Slug!"
        });
        Assert.Equal(HttpStatusCode.BadRequest, badSlug.StatusCode);

        var conflict = await SendAuthorizedJsonAsync(client, HttpMethod.Put, "/api/channel/me", first.AccessToken, new
        {
            name = "Name",
            slug = "CHANNEL2"
        });
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);

        var statsResponse = await SendAuthorizedAsync(client, HttpMethod.Get, "/api/channel/me/stats", first.AccessToken);
        Assert.Equal(HttpStatusCode.OK, statsResponse.StatusCode);
        var stats = await statsResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal(0, stats.GetProperty("videosCount").GetInt32());
        Assert.Equal(0, stats.GetProperty("totalViews").GetInt64());
        Assert.Equal(0, stats.GetProperty("commentsCount").GetInt32());
        Assert.Equal(0, stats.GetProperty("averageViews").GetDouble());

        Assert.NotEqual(Guid.Empty, second.UserId);
    }

    [Fact]
    public async Task Video_MyCrud_PaginationFilterSort_AndOwnership()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = false
        });

        var owner = await RegisterAsync(client, "owner", "owner@example.com");
        var stranger = await RegisterAsync(client, "stranger", "stranger@example.com");

        var categoryA = Guid.NewGuid();
        var categoryB = Guid.NewGuid();
        await SeedCategoriesAsync(factory, categoryA, categoryB);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/videos/my")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync($"/api/videos/my/{Guid.NewGuid()}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PutAsJsonAsync($"/api/videos/my/{Guid.NewGuid()}", new
        {
            title = "X",
            description = "d",
            videoUrl = "https://example.com/v.mp4",
            categoryId = categoryA
        })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.DeleteAsync($"/api/videos/my/{Guid.NewGuid()}")).StatusCode);

        // Валидация создания.
        Assert.Equal(HttpStatusCode.BadRequest, (await CreateVideoAsync(client, owner.AccessToken, "", "d",
            "https://example.com/v.mp4", null, categoryA)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await CreateVideoAsync(client, owner.AccessToken,
            new string('t', 201), "d", "https://example.com/v.mp4", null, categoryA)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await CreateVideoAsync(client, owner.AccessToken,
            "Title", new string('d', 5001), "https://example.com/v.mp4", null, categoryA)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await CreateVideoAsync(client, owner.AccessToken,
            "Title", "d", "not-a-url", null, categoryA)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await CreateVideoAsync(client, owner.AccessToken,
            "Title", "d", "ftp://example.com/v.mp4", null, categoryA)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await CreateVideoAsync(client, owner.AccessToken,
            "Title", "d", "https://example.com/v.mp4", "bad-thumb", categoryA)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await CreateVideoAsync(client, owner.AccessToken,
            "Title", "d", "https://example.com/v.mp4", null, Guid.Empty)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await CreateVideoAsync(client, owner.AccessToken,
            "Title", "d", "https://example.com/v.mp4", null, Guid.NewGuid())).StatusCode);

        // Создание валидных видео.
        var firstVideoId = await CreateVideoAndGetIdAsync(client, owner.AccessToken, "First", "desc",
            "https://example.com/1.mp4", "https://example.com/1.jpg", categoryA);
        await Task.Delay(5);
        var secondVideoId = await CreateVideoAndGetIdAsync(client, owner.AccessToken, "Second", "desc",
            "https://example.com/2.mp4", null, categoryB);
        await Task.Delay(5);
        var thirdVideoId = await CreateVideoAndGetIdAsync(client, owner.AccessToken, "Third", "desc",
            "https://example.com/3.mp4", null, categoryA);
        var strangerVideoId = await CreateVideoAndGetIdAsync(client, stranger.AccessToken, "Stranger", "desc",
            "https://example.com/4.mp4", null, categoryA);

        // Список: только свои, по умолчанию сортировка по дате создания (новые первыми).
        var listResponse = await SendAuthorizedAsync(client, HttpMethod.Get, "/api/videos/my", owner.AccessToken);
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var list = await listResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal(3, list.GetProperty("totalCount").GetInt32());
        Assert.Equal(1, list.GetProperty("page").GetInt32());
        Assert.Equal(20, list.GetProperty("pageSize").GetInt32());
        Assert.Equal(1, list.GetProperty("totalPages").GetInt32());
        var items = list.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(3, items.Count);
        Assert.Equal(thirdVideoId, items[0].GetProperty("id").GetGuid());
        Assert.Equal(secondVideoId, items[1].GetProperty("id").GetGuid());
        Assert.Equal(firstVideoId, items[2].GetProperty("id").GetGuid());

        // Сортировка по возрастанию даты.
        var ascResponse = await SendAuthorizedAsync(client, HttpMethod.Get, "/api/videos/my?sort=date_asc", owner.AccessToken);
        Assert.Equal(HttpStatusCode.OK, ascResponse.StatusCode);
        var ascItems = (await ascResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions))
            .GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(firstVideoId, ascItems[0].GetProperty("id").GetGuid());
        Assert.Equal(thirdVideoId, ascItems[2].GetProperty("id").GetGuid());

        // Фильтр по категории.
        var filterResponse = await SendAuthorizedAsync(client, HttpMethod.Get,
            $"/api/videos/my?categoryId={categoryA}", owner.AccessToken);
        Assert.Equal(HttpStatusCode.OK, filterResponse.StatusCode);
        var filtered = await filterResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal(2, filtered.GetProperty("totalCount").GetInt32());
        var filteredItems = filtered.GetProperty("items").EnumerateArray().ToList();
        Assert.All(filteredItems, i => Assert.Equal(categoryA, i.GetProperty("categoryId").GetGuid()));

        // Пагинация.
        var pageResponse = await SendAuthorizedAsync(client, HttpMethod.Get,
            "/api/videos/my?page=2&pageSize=2", owner.AccessToken);
        Assert.Equal(HttpStatusCode.OK, pageResponse.StatusCode);
        var page = await pageResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal(3, page.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, page.GetProperty("totalPages").GetInt32());
        var pageItems = page.GetProperty("items").EnumerateArray().ToList();
        Assert.Single(pageItems);
        Assert.Equal(firstVideoId, pageItems[0].GetProperty("id").GetGuid());

        // Некорректные параметры.
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAuthorizedAsync(client, HttpMethod.Get,
            "/api/videos/my?sort=unknown", owner.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAuthorizedAsync(client, HttpMethod.Get,
            "/api/videos/my?categoryId=00000000-0000-0000-0000-000000000000", owner.AccessToken)).StatusCode);

        // Получение своего видео и защита от IDOR.
        var ownResponse = await SendAuthorizedAsync(client, HttpMethod.Get,
            $"/api/videos/my/{firstVideoId}", owner.AccessToken);
        Assert.Equal(HttpStatusCode.OK, ownResponse.StatusCode);
        var own = await ownResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal("First", own.GetProperty("title").GetString());
        Assert.Equal("https://example.com/1.jpg", own.GetProperty("thumbnailUrl").GetString());

        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedAsync(client, HttpMethod.Get,
            $"/api/videos/my/{strangerVideoId}", owner.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedAsync(client, HttpMethod.Get,
            $"/api/videos/my/{Guid.NewGuid()}", owner.AccessToken)).StatusCode);

        // Обновление своего видео.
        var updateResponse = await SendAuthorizedJsonAsync(client, HttpMethod.Put,
            $"/api/videos/my/{firstVideoId}", owner.AccessToken, new
            {
                title = "First updated",
                description = "new desc",
                videoUrl = "https://example.com/1-new.mp4",
                thumbnailUrl = "https://example.com/1-new.jpg",
                categoryId = categoryB
            });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updatedVideo = await updateResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal("First updated", updatedVideo.GetProperty("title").GetString());
        Assert.Equal(categoryB, updatedVideo.GetProperty("categoryId").GetGuid());
        Assert.Equal(owner.UserId, updatedVideo.GetProperty("authorId").GetGuid());

        var updateInvalid = await SendAuthorizedJsonAsync(client, HttpMethod.Put,
            $"/api/videos/my/{firstVideoId}", owner.AccessToken, new
            {
                title = "",
                description = "new desc",
                videoUrl = "https://example.com/1-new.mp4",
                categoryId = categoryB
            });
        Assert.Equal(HttpStatusCode.BadRequest, updateInvalid.StatusCode);

        var updateMissingCategory = await SendAuthorizedJsonAsync(client, HttpMethod.Put,
            $"/api/videos/my/{firstVideoId}", owner.AccessToken, new
            {
                title = "Valid",
                description = "new desc",
                videoUrl = "https://example.com/1-new.mp4",
                categoryId = Guid.NewGuid()
            });
        Assert.Equal(HttpStatusCode.BadRequest, updateMissingCategory.StatusCode);

        // Чужое видео нельзя обновить или удалить — 404, данные не меняются.
        var updateForeign = await SendAuthorizedJsonAsync(client, HttpMethod.Put,
            $"/api/videos/my/{strangerVideoId}", owner.AccessToken, new
            {
                title = "Hacked",
                description = "d",
                videoUrl = "https://example.com/4.mp4",
                categoryId = categoryA
            });
        Assert.Equal(HttpStatusCode.NotFound, updateForeign.StatusCode);

        var deleteForeign = await SendAuthorizedAsync(client, HttpMethod.Delete,
            $"/api/videos/my/{strangerVideoId}", owner.AccessToken);
        Assert.Equal(HttpStatusCode.NotFound, deleteForeign.StatusCode);

        var strangerStillHas = await SendAuthorizedAsync(client, HttpMethod.Get,
            $"/api/videos/my/{strangerVideoId}", stranger.AccessToken);
        Assert.Equal(HttpStatusCode.OK, strangerStillHas.StatusCode);

        // Добавляем комментарии к удаляемому видео, чтобы проверить каскадное удаление.
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.Comments.AddRange(
                new Comment { AuthorId = owner.UserId, VideoId = firstVideoId, Text = "first" },
                new Comment { AuthorId = stranger.UserId, VideoId = firstVideoId, Text = "second" });
            await db.SaveChangesAsync();
        }

        // Удаление своего видео.
        var deleteOwn = await SendAuthorizedAsync(client, HttpMethod.Delete,
            $"/api/videos/my/{firstVideoId}", owner.AccessToken);
        Assert.Equal(HttpStatusCode.OK, deleteOwn.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedAsync(client, HttpMethod.Get,
            $"/api/videos/my/{firstVideoId}", owner.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedAsync(client, HttpMethod.Get,
            $"/api/videos/{firstVideoId}", owner.AccessToken)).StatusCode);

        // Повторное удаление безопасно: видео уже нет.
        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedAsync(client, HttpMethod.Delete,
            $"/api/videos/my/{firstVideoId}", owner.AccessToken)).StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            Assert.False(await db.Comments.AnyAsync(c => c.VideoId == firstVideoId));
            Assert.True(await db.Videos.AnyAsync(v => v.Id == secondVideoId));
        }

        var listAfterDelete = await SendAuthorizedAsync(client, HttpMethod.Get, "/api/videos/my", owner.AccessToken);
        var listAfter = await listAfterDelete.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal(2, listAfter.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task ChannelStats_AggregatesOnlyOwnVideos()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = false
        });

        var owner = await RegisterAsync(client, "statsowner", "statsowner@example.com");
        var other = await RegisterAsync(client, "statsother", "statsother@example.com");

        var categoryId = Guid.NewGuid();
        await SeedCategoriesAsync(factory, categoryId);

        var ownerVideoA = await CreateVideoAndGetIdAsync(client, owner.AccessToken, "A", "d",
            "https://example.com/a.mp4", null, categoryId);
        var ownerVideoB = await CreateVideoAndGetIdAsync(client, owner.AccessToken, "B", "d",
            "https://example.com/b.mp4", null, categoryId);
        var otherVideo = await CreateVideoAndGetIdAsync(client, other.AccessToken, "C", "d",
            "https://example.com/c.mp4", null, categoryId);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var videoA = await db.Videos.SingleAsync(v => v.Id == ownerVideoA);
            var videoB = await db.Videos.SingleAsync(v => v.Id == ownerVideoB);
            var videoOther = await db.Videos.SingleAsync(v => v.Id == otherVideo);
            videoA.ViewsCount = 10;
            videoB.ViewsCount = 20;
            videoOther.ViewsCount = 100;

            db.Comments.AddRange(
                new Comment { AuthorId = other.UserId, VideoId = ownerVideoA, Text = "c1" },
                new Comment { AuthorId = other.UserId, VideoId = ownerVideoA, Text = "c2" },
                new Comment { AuthorId = owner.UserId, VideoId = otherVideo, Text = "c3" });

            await db.SaveChangesAsync();
        }

        var statsResponse = await SendAuthorizedAsync(client, HttpMethod.Get,
            "/api/channel/me/stats", owner.AccessToken);
        Assert.Equal(HttpStatusCode.OK, statsResponse.StatusCode);
        var stats = await statsResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal(2, stats.GetProperty("videosCount").GetInt32());
        Assert.Equal(30, stats.GetProperty("totalViews").GetInt64());
        Assert.Equal(2, stats.GetProperty("commentsCount").GetInt32());
        Assert.Equal(15, stats.GetProperty("averageViews").GetDouble());

        var otherStatsResponse = await SendAuthorizedAsync(client, HttpMethod.Get,
            "/api/channel/me/stats", other.AccessToken);
        var otherStats = await otherStatsResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal(1, otherStats.GetProperty("videosCount").GetInt32());
        Assert.Equal(100, otherStats.GetProperty("totalViews").GetInt64());
        Assert.Equal(1, otherStats.GetProperty("commentsCount").GetInt32());
        Assert.Equal(100, otherStats.GetProperty("averageViews").GetDouble());
    }

    [Fact]
    public async Task Channel_Avatar_UploadReplaceGetDelete_AndValidation()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = false
        });

        var owner = await RegisterAsync(client, "chavatar", "chavatar@example.com", "Channel Avatar");
        var stranger = await RegisterAsync(client, "chstranger", "chstranger@example.com");

        var channelResponse = await SendAuthorizedAsync(client, HttpMethod.Get, "/api/channel/me", owner.AccessToken);
        var channel = await channelResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        var channelId = channel.GetProperty("id").GetGuid();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync("/api/channel/me/avatar",
            new MultipartFormDataContent())).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.DeleteAsync("/api/channel/me/avatar")).StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/channel/{channelId}/avatar")).StatusCode);

        var invalidResponse = await SendChannelImageAsync(client, owner.AccessToken, "/api/channel/me/avatar",
            "notes.txt", "text/plain", "not an image"u8.ToArray());
        Assert.Equal(HttpStatusCode.BadRequest, invalidResponse.StatusCode);

        var tooLarge = new byte[3 * 1024 * 1024 + 1];
        var tooLargeResponse = await SendChannelImageAsync(client, owner.AccessToken, "/api/channel/me/avatar",
            "big.png", "image/png", tooLarge);
        Assert.Equal(HttpStatusCode.BadRequest, tooLargeResponse.StatusCode);

        var corruptedPng = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3, 4 };
        var corruptedResponse = await SendChannelImageAsync(client, owner.AccessToken, "/api/channel/me/avatar",
            "corrupted.png", "image/png", corruptedPng);
        Assert.Equal(HttpStatusCode.BadRequest, corruptedResponse.StatusCode);

        var hugeDimensions = CreateImageBytes("png", 4097, 1);
        var hugeDimensionsResponse = await SendChannelImageAsync(client, owner.AccessToken, "/api/channel/me/avatar",
            "huge.png", "image/png", hugeDimensions);
        Assert.Equal(HttpStatusCode.BadRequest, hugeDimensionsResponse.StatusCode);

        var png = CreateImageBytes("png");
        var uploadResponse = await SendChannelImageAsync(client, owner.AccessToken, "/api/channel/me/avatar",
            "avatar.png", "image/png", png);
        Assert.Equal(HttpStatusCode.OK, uploadResponse.StatusCode);
        var uploaded = await uploadResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        var avatarUrl = uploaded.GetProperty("avatarUrl").GetString();
        Assert.NotNull(avatarUrl);
        Assert.StartsWith($"/api/channel/{channelId}/avatar?v=", avatarUrl);

        var publicGet = await client.GetAsync(avatarUrl);
        Assert.Equal(HttpStatusCode.OK, publicGet.StatusCode);
        Assert.Equal("image/png", publicGet.Content.Headers.ContentType?.MediaType);
        Assert.NotEmpty(await publicGet.Content.ReadAsByteArrayAsync());

        // Аватар канала не затрагивает аватар пользователя.
        var userMe = await SendAuthorizedAsync(client, HttpMethod.Get, "/api/users/me", owner.AccessToken);
        var profile = await userMe.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal(JsonValueKind.Null, profile.GetProperty("avatarUrl").ValueKind);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedAsync(client, HttpMethod.Get,
            "/api/users/me/avatar", owner.AccessToken)).StatusCode);

        // Чужой канал не затронут.
        var strangerMe = await SendAuthorizedAsync(client, HttpMethod.Get, "/api/channel/me", stranger.AccessToken);
        var strangerChannel = await strangerMe.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal(JsonValueKind.Null, strangerChannel.GetProperty("avatarUrl").ValueKind);

        var jpeg = CreateImageBytes("jpeg", 16, 16);
        var replaceResponse = await SendChannelImageAsync(client, owner.AccessToken, "/api/channel/me/avatar",
            "avatar.jpg", "image/jpeg", jpeg);
        Assert.Equal(HttpStatusCode.OK, replaceResponse.StatusCode);

        var replacedGet = await client.GetAsync($"/api/channel/{channelId}/avatar");
        Assert.Equal(HttpStatusCode.OK, replacedGet.StatusCode);
        Assert.Equal("image/jpeg", replacedGet.Content.Headers.ContentType?.MediaType);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            Assert.Equal(1, await db.ChannelImages.CountAsync(
                i => i.ChannelId == channelId && i.Kind == ChannelImageKind.Avatar));
        }

        var deleteResponse = await SendAuthorizedAsync(client, HttpMethod.Delete, "/api/channel/me/avatar", owner.AccessToken);
        Assert.Equal(HttpStatusCode.OK, deleteResponse.StatusCode);
        var deleted = await deleteResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal(JsonValueKind.Null, deleted.GetProperty("avatarUrl").ValueKind);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/channel/{channelId}/avatar")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAuthorizedAsync(client, HttpMethod.Delete,
            "/api/channel/me/avatar", owner.AccessToken)).StatusCode);
    }

    [Fact]
    public async Task Channel_Banner_UploadReplaceDelete_AndValidation()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = false
        });

        var owner = await RegisterAsync(client, "chbanner", "chbanner@example.com", "Channel Banner");
        var stranger = await RegisterAsync(client, "chbanner2", "chbanner2@example.com");

        var channelResponse = await SendAuthorizedAsync(client, HttpMethod.Get, "/api/channel/me", owner.AccessToken);
        var channel = await channelResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        var channelId = channel.GetProperty("id").GetGuid();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync("/api/channel/me/banner",
            new MultipartFormDataContent())).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.DeleteAsync("/api/channel/me/banner")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/channel/{channelId}/banner")).StatusCode);

        var invalidResponse = await SendChannelImageAsync(client, owner.AccessToken, "/api/channel/me/banner",
            "banner.gif", "image/gif", "GIF89a"u8.ToArray());
        Assert.Equal(HttpStatusCode.BadRequest, invalidResponse.StatusCode);

        var tooLarge = new byte[5 * 1024 * 1024 + 1];
        var tooLargeResponse = await SendChannelImageAsync(client, owner.AccessToken, "/api/channel/me/banner",
            "big.png", "image/png", tooLarge);
        Assert.Equal(HttpStatusCode.BadRequest, tooLargeResponse.StatusCode);

        var hugeDimensions = CreateImageBytes("png", 4097, 1);
        var hugeDimensionsResponse = await SendChannelImageAsync(client, owner.AccessToken, "/api/channel/me/banner",
            "huge.png", "image/png", hugeDimensions);
        Assert.Equal(HttpStatusCode.BadRequest, hugeDimensionsResponse.StatusCode);

        var png = CreateImageBytes("png", 100, 30);
        var uploadResponse = await SendChannelImageAsync(client, owner.AccessToken, "/api/channel/me/banner",
            "banner.png", "image/png", png);
        Assert.Equal(HttpStatusCode.OK, uploadResponse.StatusCode);
        var uploaded = await uploadResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        var bannerUrl = uploaded.GetProperty("bannerUrl").GetString();
        Assert.NotNull(bannerUrl);
        Assert.StartsWith($"/api/channel/{channelId}/banner?v=", bannerUrl);

        var publicGet = await client.GetAsync(bannerUrl);
        Assert.Equal(HttpStatusCode.OK, publicGet.StatusCode);
        Assert.Equal("image/png", publicGet.Content.Headers.ContentType?.MediaType);
        Assert.NotEmpty(await publicGet.Content.ReadAsByteArrayAsync());

        // Обложка чужого канала не меняется.
        var strangerMe = await SendAuthorizedAsync(client, HttpMethod.Get, "/api/channel/me", stranger.AccessToken);
        var strangerChannel = await strangerMe.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal(JsonValueKind.Null, strangerChannel.GetProperty("bannerUrl").ValueKind);

        var jpeg = CreateImageBytes("jpeg", 200, 50);
        var replaceResponse = await SendChannelImageAsync(client, owner.AccessToken, "/api/channel/me/banner",
            "banner.jpg", "image/jpeg", jpeg);
        Assert.Equal(HttpStatusCode.OK, replaceResponse.StatusCode);

        var replacedGet = await client.GetAsync($"/api/channel/{channelId}/banner");
        Assert.Equal(HttpStatusCode.OK, replacedGet.StatusCode);
        Assert.Equal("image/jpeg", replacedGet.Content.Headers.ContentType?.MediaType);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            Assert.Equal(1, await db.ChannelImages.CountAsync(
                i => i.ChannelId == channelId && i.Kind == ChannelImageKind.Banner));
        }

        var deleteResponse = await SendAuthorizedAsync(client, HttpMethod.Delete, "/api/channel/me/banner", owner.AccessToken);
        Assert.Equal(HttpStatusCode.OK, deleteResponse.StatusCode);
        var deleted = await deleteResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal(JsonValueKind.Null, deleted.GetProperty("bannerUrl").ValueKind);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/channel/{channelId}/banner")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAuthorizedAsync(client, HttpMethod.Delete,
            "/api/channel/me/banner", owner.AccessToken)).StatusCode);
    }

    private static byte[] CreateImageBytes(string format, int width = 8, int height = 8)
    {
        using var image = new Image<Rgba32>(width, height);
        using var stream = new MemoryStream();

        switch (format)
        {
            case "png":
                image.SaveAsPng(stream);
                break;
            case "jpeg":
                image.SaveAsJpeg(stream);
                break;
            case "webp":
                image.SaveAsWebp(stream);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(format));
        }

        return stream.ToArray();
    }

    private static Task<HttpResponseMessage> SendChannelImageAsync(
        HttpClient client,
        string accessToken,
        string url,
        string fileName,
        string contentType,
        byte[] content)
    {
        var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(file, "file", fileName);

        var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = form
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client.SendAsync(request);
    }

    private static async Task SeedCategoriesAsync(AuthApiFactory factory, params Guid[] categoryIds)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        foreach (var categoryId in categoryIds)
        {
            db.Categories.Add(new Category { Id = categoryId, Name = $"Category {categoryId:N}" });
        }

        await db.SaveChangesAsync();
    }

    private static async Task<(string AccessToken, Guid UserId)> RegisterAsync(
        HttpClient client,
        string userName,
        string email,
        string? displayName = null)
    {
        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            userName,
            email,
            password = Password,
            displayName
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);

        return (
            body.GetProperty("accessToken").GetString()!,
            body.GetProperty("user").GetProperty("id").GetGuid());
    }

    private static Task<HttpResponseMessage> CreateVideoAsync(
        HttpClient client,
        string accessToken,
        string title,
        string description,
        string videoUrl,
        string? thumbnailUrl,
        Guid categoryId)
    {
        return SendAuthorizedJsonAsync(client, HttpMethod.Post, "/api/video", accessToken, new
        {
            title,
            description,
            videoUrl,
            thumbnailUrl,
            categoryId
        });
    }

    private static async Task<Guid> CreateVideoAndGetIdAsync(
        HttpClient client,
        string accessToken,
        string title,
        string description,
        string videoUrl,
        string? thumbnailUrl,
        Guid categoryId)
    {
        var response = await CreateVideoAsync(client, accessToken, title, description, videoUrl, thumbnailUrl, categoryId);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        return body.GetProperty("id").GetGuid();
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

    private static Task<HttpResponseMessage> SendAuthorizedJsonAsync(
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
}
