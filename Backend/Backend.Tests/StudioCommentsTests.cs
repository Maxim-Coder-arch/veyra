using System.Net;
using System.Text.Json;
using Backend.Application.Contracts.Studio;
using Backend.Application.Studio;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;
using static Backend.Tests.WatchTestSupport;

namespace Backend.Tests;

public sealed class StudioCommentsTests
{
    private const string Path = "/api/studio/comments";

    [Fact]
    public void SearchFiltersAndPaginatedProjectionTranslateToPostgreSql()
    {
        using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql("Host=localhost;Database=translation_only").Options);
        var owner = Guid.NewGuid();
        var scope = StudioCommentsQuery.ForOwner(db, owner, Guid.NewGuid(), DateTime.UtcNow);
        var filtered = StudioCommentsQuery.Filter(scope, new StudioCommentFilters(
            "_50%", VideoContentType.Short, "published", "answered", "old"), owner, postgres: true);
        var sql = StudioCommentsQuery.Project(StudioCommentsQuery.Sort(filtered, "old").Skip(20).Take(21), owner)
            .ToQueryString();
        Assert.Contains("ILIKE", sql);
        Assert.Contains("EXISTS", sql);
        Assert.Contains("LIMIT", sql);
        Assert.Contains("OFFSET", sql);
        Assert.Contains("ORDER BY", sql);
    }

    [Fact]
    public async Task CombinesSearchWithFormatReplyStatusAndPagination()
    {
        await using var factory = new AuthApiFactory();
        using var client = CreateClient(factory);
        var owner = await RegisterAsync(client, "studcommentowner", "studcommentowner@example.com");
        var viewer = await RegisterAsync(client, "studcommentviewer", "studcommentviewer@example.com");
        var category = await CreateCategoryAsync(factory, "Comments Studio formats");
        var video = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, category, title: "Тайный маяк");
        var shortId = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, category, title: "Горное озеро", contentType: VideoContentType.Short);
        var foreign = await TestVideoSeeder.SeedVideoAsync(factory, viewer.UserId, category, title: "Горное озеро");
        var now = DateTime.UtcNow;
        var early = await AddCommentAsync(factory, viewer.UserId, shortId, "water 50%", createdAt: now.AddHours(-3));
        var later = await AddCommentAsync(factory, viewer.UserId, shortId, "water 55%", createdAt: now.AddHours(-2));
        var videoComment = await AddCommentAsync(factory, viewer.UserId, video, "Water without Short", createdAt: now.AddHours(-1));
        var foreignComment = await AddCommentAsync(factory, owner.UserId, foreign, "water 50%", createdAt: now);
        await AddCommentAsync(factory, viewer.UserId, shortId, "Viewer-only reply", early, depth: 1, createdAt: now);
        await AddCommentAsync(factory, owner.UserId, shortId, "Owner reply", later, depth: 1, createdAt: now);

        var filter = $"{Path}?search=WATER&contentType=Short&sort=old&limit=1&focus={foreignComment}";
        var first = await GetJsonAsync(client, filter, owner.AccessToken);
        var row = Item(first);
        Assert.Equal(early, row.GetProperty("id").GetGuid());
        Assert.Equal(1, row.GetProperty("repliesCount").GetInt32());
        Assert.False(row.GetProperty("hasOwnerReply").GetBoolean());
        Assert.True(first.GetProperty("hasMore").GetBoolean());
        Assert.Equal(JsonValueKind.Null, first.GetProperty("focus").ValueKind);
        Assert.Equal(later, Item(await GetJsonAsync(client, filter + "&page=2", owner.AccessToken)).GetProperty("id").GetGuid());

        var answered = Item(await GetJsonAsync(client, $"{Path}?search={Uri.EscapeDataString("ГОРНОЕ ОЗЕРО")}&reply=answered&contentType=Short", owner.AccessToken));
        Assert.Equal(later, answered.GetProperty("id").GetGuid());
        Assert.True(answered.GetProperty("hasOwnerReply").GetBoolean());
        Assert.Equal(videoComment, Item(await GetJsonAsync(client,
            $"{Path}?search=STUDCOMMENTVIEWER&contentType=Video&reply=unanswered", owner.AccessToken)).GetProperty("id").GetGuid());
        Assert.Equal(early, Item(await GetJsonAsync(client, $"{Path}?search=50%25&contentType=Short", owner.AccessToken)).GetProperty("id").GetGuid());
        Assert.Empty((await GetJsonAsync(client, $"{Path}?status=deleted", owner.AccessToken)).GetProperty("items").EnumerateArray());
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAuthorizedAsync(client, HttpMethod.Get, $"{Path}?status=hidden", owner.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(Path)).StatusCode);
    }

    [Fact]
    public async Task OwnerCanReplyAndRemoveWithoutDestroyingTheThread()
    {
        await using var factory = new AuthApiFactory();
        using var client = CreateClient(factory);
        var owner = await RegisterAsync(client, "studmoderator", "studmoderator@example.com");
        var viewer = await RegisterAsync(client, "studvisitor", "studvisitor@example.com");
        var category = await CreateCategoryAsync(factory, "Studio moderation");
        var video = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, category);
        var comment = await AddCommentAsync(factory, viewer.UserId, video, "Visitor comment");
        var repliesPath = $"{Path}/{comment}/replies";
        var deletionPath = $"{Path}/{comment}";

        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedAsync(client, HttpMethod.Get, repliesPath, viewer.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedJsonAsync(client, HttpMethod.Post, repliesPath,
            viewer.AccessToken, new { text = "Not in my Studio" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedAsync(client, HttpMethod.Delete, deletionPath, viewer.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedAsync(client, HttpMethod.Delete, $"/api/comments/{comment}", owner.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAuthorizedJsonAsync(client, HttpMethod.Post, repliesPath,
            owner.AccessToken, new { text = "  " })).StatusCode);

        var created = await SendAuthorizedJsonAsync(client, HttpMethod.Post, repliesPath, owner.AccessToken, new { text = "  Спасибо!  " });
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        var reply = await ReadJsonAsync(created);
        Assert.Equal(comment, reply.GetProperty("parentCommentId").GetGuid());
        Assert.Equal("Спасибо!", reply.GetProperty("text").GetString());
        Assert.True(reply.GetProperty("isVideoAuthor").GetBoolean());

        await AddCommentAsync(factory, viewer.UserId, video, "Second reply", comment, depth: 1, createdAt: DateTime.UtcNow.AddSeconds(1));
        var firstBranch = await GetJsonAsync(client, repliesPath + "?limit=1", owner.AccessToken);
        Assert.True(firstBranch.GetProperty("hasMore").GetBoolean());
        Assert.Equal(reply.GetProperty("id").GetGuid(), Item(firstBranch).GetProperty("id").GetGuid());
        var cursor = Uri.EscapeDataString(firstBranch.GetProperty("nextCursor").GetString()!);
        var next = Item(await GetJsonAsync(client, repliesPath + "?limit=1&cursor=" + cursor, owner.AccessToken));
        Assert.Equal("Second reply", next.GetProperty("text").GetString());

        Assert.Equal(HttpStatusCode.NoContent, (await SendAuthorizedAsync(client, HttpMethod.Delete, deletionPath, owner.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await SendAuthorizedAsync(client, HttpMethod.Delete, deletionPath, owner.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedJsonAsync(client, HttpMethod.Post, repliesPath,
            owner.AccessToken, new { text = "Late reply" })).StatusCode);
        var deleted = Item(await GetJsonAsync(client, $"{Path}?status=deleted&focus={comment}", owner.AccessToken));
        Assert.True(deleted.GetProperty("isDeleted").GetBoolean());
        Assert.Equal(string.Empty, deleted.GetProperty("text").GetString());
        Assert.Equal(2, deleted.GetProperty("repliesCount").GetInt32());
        Assert.Equal(comment, (await GetJsonAsync(client, $"{Path}?focus={comment}", owner.AccessToken)).GetProperty("focus").GetProperty("id").GetGuid());
        Assert.Equal(2, (await GetJsonAsync(client, repliesPath, owner.AccessToken)).GetProperty("items").GetArrayLength());
        Assert.True(Item(await GetJsonAsync(client, $"/api/videos/{video}/comments", null)).GetProperty("isDeleted").GetBoolean());
    }

    private static JsonElement Item(JsonElement page) => Assert.Single(page.GetProperty("items").EnumerateArray());
}
