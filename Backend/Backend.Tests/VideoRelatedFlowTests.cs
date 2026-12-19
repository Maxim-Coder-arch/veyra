using System.Net;
using System.Text.Json;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static Backend.Tests.WatchTestSupport;

namespace Backend.Tests;

public class VideoRelatedFlowTests
{
    [Fact]
    public async Task Related_FiltersCandidatesAndOrdersDeterministically()
    {
        await using var factory = new AuthApiFactory();
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "relowner", "relowner@example.com");
        var otherAuthor = await RegisterAsync(client, "relother", "relother@example.com");
        var hiddenAuthor = await RegisterAsync(client, "relhidden", "relhidden@example.com");
        var viewer = await RegisterAsync(client, "relviewer", "relviewer@example.com");
        var categoryA = await CreateCategoryAsync(factory, "Related A");
        var categoryB = await CreateCategoryAsync(factory, "Related B");
        var baseTime = new DateTime(2026, 4, 1, 9, 0, 0, DateTimeKind.Utc);

        var currentId = await TestVideoSeeder.SeedVideoAsync(
            factory, owner.UserId, categoryA, title: "current", createdAt: baseTime);

        var sameChannelSameCategory = await TestVideoSeeder.SeedVideoAsync(
            factory, owner.UserId, categoryA, title: "same channel same category", createdAt: baseTime.AddHours(1));
        var sameCategoryOtherAuthor = await TestVideoSeeder.SeedVideoAsync(
            factory, otherAuthor.UserId, categoryA, title: "same category other author", createdAt: baseTime.AddHours(2));
        var otherCategorySameOwner = await TestVideoSeeder.SeedVideoAsync(
            factory, owner.UserId, categoryB, title: "other category same owner", createdAt: baseTime.AddHours(1));
        var otherCategoryOtherAuthor = await TestVideoSeeder.SeedVideoAsync(
            factory, otherAuthor.UserId, categoryB, title: "other category other author", createdAt: baseTime.AddHours(3));
        var hiddenAuthorVideo = await TestVideoSeeder.SeedVideoAsync(
            factory, hiddenAuthor.UserId, categoryA, title: "hidden author", createdAt: baseTime.AddHours(4));

        // Исключаемые кандидаты: Shorts, private, processing, unlisted.
        await TestVideoSeeder.SeedVideoAsync(
            factory, owner.UserId, categoryA, title: "short", createdAt: baseTime.AddHours(5),
            contentType: VideoContentType.Short);
        await TestVideoSeeder.SeedVideoAsync(
            factory, owner.UserId, categoryA, title: "private", createdAt: baseTime.AddHours(5),
            visibility: VideoVisibility.Private);
        await TestVideoSeeder.SeedVideoAsync(
            factory, owner.UserId, categoryA, title: "processing", createdAt: baseTime.AddHours(5),
            status: VideoStatus.Processing);
        await TestVideoSeeder.SeedVideoAsync(
            factory, owner.UserId, categoryA, title: "unlisted", createdAt: baseTime.AddHours(5),
            visibility: VideoVisibility.Unlisted);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var video = await db.Videos.SingleAsync(v => v.Id == sameChannelSameCategory);
            video.ViewsCount = 100;
            await db.SaveChangesAsync();

            var hiddenUser = await db.User
                .Include(u => u.PrivacySettings)
                .SingleAsync(u => u.Id == hiddenAuthor.UserId);
            hiddenUser.PrivacySettings!.IsProfilePublic = false;
            await db.SaveChangesAsync();
        }

        var related = await GetJsonAsync(client, $"/api/videos/{currentId}/related", null);
        var items = related.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(4, items.Count);
        Assert.False(related.GetProperty("hasMore").GetBoolean());
        Assert.Equal(JsonValueKind.Null, related.GetProperty("nextCursor").ValueKind);

        var titles = items.Select(item => item.GetProperty("title").GetString()).ToList();
        Assert.Equal(
            new[]
            {
                "same channel same category",
                "same category other author",
                "other category same owner",
                "other category other author"
            },
            titles);
        Assert.DoesNotContain(items, item => item.GetProperty("videoId").GetGuid() == currentId);
        Assert.DoesNotContain(items, item => item.GetProperty("videoId").GetGuid() == hiddenAuthorVideo);
        Assert.Equal(sameChannelSameCategory, items[0].GetProperty("videoId").GetGuid());

        // Пагинация с курсором детерминирована и не даёт дублей.
        var page1 = await GetJsonAsync(client, $"/api/videos/{currentId}/related?limit=2", null);
        var page1Items = page1.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(2, page1Items.Count);
        Assert.True(page1.GetProperty("hasMore").GetBoolean());
        var cursor = page1.GetProperty("nextCursor").GetString();
        Assert.False(string.IsNullOrWhiteSpace(cursor));

        var page1Repeat = await GetJsonAsync(client, $"/api/videos/{currentId}/related?limit=2", null);
        Assert.Equal(page1.GetRawText(), page1Repeat.GetRawText());

        var page2 = await GetJsonAsync(
            client, $"/api/videos/{currentId}/related?limit=2&cursor={Uri.EscapeDataString(cursor!)}", null);
        var page2Items = page2.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(2, page2Items.Count);
        Assert.False(page2.GetProperty("hasMore").GetBoolean());

        var combined = page1Items.Concat(page2Items).Select(item => item.GetProperty("videoId").GetGuid()).ToList();
        Assert.Equal(items.Select(item => item.GetProperty("videoId").GetGuid()), combined);

        // Ограничение limit и валидация курсора.
        var clamped = await GetJsonAsync(client, $"/api/videos/{currentId}/related?limit=500", null);
        Assert.Equal(4, clamped.GetProperty("items").GetArrayLength());
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAuthorizedAsync(
            client, HttpMethod.Get, $"/api/videos/{currentId}/related?cursor=bad", null)).StatusCode);

        // Скрытый автор видит собственные видео в related (он — viewer).
        var hiddenOwn = await GetJsonAsync(client, $"/api/videos/{currentId}/related", hiddenAuthor.AccessToken);
        Assert.Contains(hiddenOwn.GetProperty("items").EnumerateArray(),
            item => item.GetProperty("videoId").GetGuid() == hiddenAuthorVideo);

        // Текущее недоступное видео — 404 для анонима и чужих, 200 для владельца.
        var privateCurrent = await TestVideoSeeder.SeedVideoAsync(
            factory, owner.UserId, categoryA, title: "private current", visibility: VideoVisibility.Private);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedAsync(
            client, HttpMethod.Get, $"/api/videos/{privateCurrent}/related", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedAsync(
            client, HttpMethod.Get, $"/api/videos/{privateCurrent}/related", viewer.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAuthorizedAsync(
            client, HttpMethod.Get, $"/api/videos/{privateCurrent}/related", owner.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedAsync(
            client, HttpMethod.Get, $"/api/videos/{Guid.NewGuid()}/related", null)).StatusCode);

        // DTO — VideoCardResponse с автором, каналом и категорией.
        var card = items[0];
        Assert.Equal("Related A", card.GetProperty("categoryName").GetString());
        Assert.Equal("relowner", card.GetProperty("channelName").GetString());
        Assert.Equal("relowner", card.GetProperty("channelSlug").GetString());
        Assert.Equal(owner.UserId, card.GetProperty("authorId").GetGuid());
        Assert.Equal("relowner", card.GetProperty("authorName").GetString());
        Assert.Equal(100, card.GetProperty("viewsCount").GetInt64());
        Assert.Equal(baseTime.AddHours(1), card.GetProperty("publishedAt").GetDateTime());
        Assert.Equal(
            VideoContentType.Video,
            Enum.Parse<VideoContentType>(card.GetProperty("contentType").GetString()!, ignoreCase: true));
    }

    [Fact]
    public async Task Related_LimitsConsecutiveVideosOfSameAuthor()
    {
        await using var factory = new AuthApiFactory();
        using var client = CreateClient(factory);

        var authorA = await RegisterAsync(client, "relauthora", "relauthora@example.com");
        var authorB = await RegisterAsync(client, "relauthorb", "relauthorb@example.com");
        var categoryA = await CreateCategoryAsync(factory, "Related limit A");
        var categoryB = await CreateCategoryAsync(factory, "Related limit B");
        var baseTime = new DateTime(2026, 5, 1, 9, 0, 0, DateTimeKind.Utc);

        var currentId = await TestVideoSeeder.SeedVideoAsync(
            factory, authorA.UserId, categoryA, title: "current", createdAt: baseTime);

        var authorAVideos = new List<Guid>();
        for (var i = 1; i <= 5; i++)
        {
            authorAVideos.Add(await TestVideoSeeder.SeedVideoAsync(
                factory, authorA.UserId, categoryA, title: $"A{i}", createdAt: baseTime.AddMinutes(10 + i)));
        }

        var authorBVideos = new List<Guid>();
        for (var i = 1; i <= 2; i++)
        {
            authorBVideos.Add(await TestVideoSeeder.SeedVideoAsync(
                factory, authorB.UserId, categoryB, title: $"B{i}", createdAt: baseTime.AddMinutes(20 + i)));
        }

        var related = await GetJsonAsync(client, $"/api/videos/{currentId}/related?limit=10", null);
        var items = related.GetProperty("items").EnumerateArray().ToList();
        var ids = items.Select(item => item.GetProperty("videoId").GetGuid()).ToList();

        // Пять A и два B: после двух A подряд следующие A пропускаются, поэтому в выдачу
        // попадают только 2 A (A5, A4) и 2 B — нигде нет трёх видео одного автора подряд.
        Assert.Equal(4, ids.Count);
        Assert.Equal(ids.Count, ids.Distinct().Count());
        Assert.DoesNotContain(authorAVideos[0], ids);
        Assert.DoesNotContain(authorAVideos[1], ids);
        Assert.DoesNotContain(authorAVideos[2], ids);
        Assert.Contains(authorAVideos[3], ids);
        Assert.Contains(authorAVideos[4], ids);
        Assert.Contains(authorBVideos[0], ids);
        Assert.Contains(authorBVideos[1], ids);
        Assert.False(related.GetProperty("hasMore").GetBoolean());

        var authors = items.Select(item => item.GetProperty("authorId").GetGuid()).ToList();
        for (var i = 0; i + 2 < authors.Count; i++)
        {
            Assert.False(
                authors[i] == authors[i + 1] && authors[i + 1] == authors[i + 2],
                "Три видео одного автора подряд недопустимы");
        }

        // Пагинация по 2 сохраняет ограничение, детерминизм и не даёт дублей.
        var page1 = await GetJsonAsync(client, $"/api/videos/{currentId}/related?limit=2", null);
        var page1Ids = page1.GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("videoId").GetGuid()).ToList();
        Assert.Equal(2, page1Ids.Count);
        Assert.True(page1.GetProperty("hasMore").GetBoolean());

        var page2 = await GetJsonAsync(
            client,
            $"/api/videos/{currentId}/related?limit=2&cursor={Uri.EscapeDataString(page1.GetProperty("nextCursor").GetString()!)}",
            null);
        var page2Ids = page2.GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("videoId").GetGuid()).ToList();
        Assert.Equal(2, page2Ids.Count);
        Assert.False(page2.GetProperty("hasMore").GetBoolean());
        Assert.Equal(ids, page1Ids.Concat(page2Ids));
    }

    [Fact]
    public async Task Related_OrdersByPopularityFreshnessAndIdTieBreaker()
    {
        await using var factory = new AuthApiFactory();
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "relorderowner", "relorderowner@example.com");
        var author1 = await RegisterAsync(client, "relorderauthor1", "relorderauthor1@example.com");
        var author2 = await RegisterAsync(client, "relorderauthor2", "relorderauthor2@example.com");
        var author3 = await RegisterAsync(client, "relorderauthor3", "relorderauthor3@example.com");
        var categoryCurrent = await CreateCategoryAsync(factory, "Order current");
        var categoryOther = await CreateCategoryAsync(factory, "Order other");
        var baseTime = new DateTime(2026, 6, 1, 9, 0, 0, DateTimeKind.Utc);

        var currentId = await TestVideoSeeder.SeedVideoAsync(
            factory, owner.UserId, categoryCurrent, title: "current", createdAt: baseTime);

        var popular = await TestVideoSeeder.SeedVideoAsync(
            factory, author1.UserId, categoryOther, title: "popular", createdAt: baseTime.AddHours(1));
        var fresh = await TestVideoSeeder.SeedVideoAsync(
            factory, author2.UserId, categoryOther, title: "fresh", createdAt: baseTime.AddHours(3));
        var older = await TestVideoSeeder.SeedVideoAsync(
            factory, author3.UserId, categoryOther, title: "older", createdAt: baseTime.AddHours(2));

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var popularVideo = await db.Videos.SingleAsync(v => v.Id == popular);
            popularVideo.ViewsCount = 2000;
            await db.SaveChangesAsync();
        }

        var related = await GetJsonAsync(client, $"/api/videos/{currentId}/related?limit=10", null);
        var titles = related.GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("title").GetString()).ToList();
        Assert.Equal(new[] { "popular", "fresh", "older" }, titles);

        // Одинаковая популярность и дата — tie-breaker по Id desc.
        var tieTime = baseTime.AddMinutes(30);
        var tieA = await TestVideoSeeder.SeedVideoAsync(
            factory, author2.UserId, categoryOther, title: "tie a", createdAt: tieTime);
        var tieB = await TestVideoSeeder.SeedVideoAsync(
            factory, author3.UserId, categoryOther, title: "tie b", createdAt: tieTime);

        var withTie = await GetJsonAsync(client, $"/api/videos/{currentId}/related?limit=10", null);
        var tieTitles = withTie.GetProperty("items").EnumerateArray()
            .Where(item => item.GetProperty("publishedAt").GetDateTime() == tieTime)
            .Select(item => item.GetProperty("videoId").GetGuid())
            .ToList();
        Assert.Equal(2, tieTitles.Count);
        var expectedFirst = tieA.CompareTo(tieB) > 0 ? tieA : tieB;
        Assert.Equal(expectedFirst, tieTitles[0]);
    }
}
