using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static Backend.Tests.WatchTestSupport;

namespace Backend.Tests;

public class CommentsFlowTests
{
    [Fact]
    public async Task Comments_NestedReplies_ValidationAndDto()
    {
        await using var factory = new AuthApiFactory();
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "watchowner", "watchowner@example.com");
        var commenter = await RegisterAsync(client, "watchcommenter", "watchcommenter@example.com");
        var categoryId = await CreateCategoryAsync(factory, "Watch category");
        var videoId = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId);

        // Корневой комментарий: DTO содержит автора, канал, флаги и счётчики.
        var rootResponse = await SendAuthorizedJsonAsync(
            client, HttpMethod.Post, $"/api/videos/{videoId}/comments", commenter.AccessToken,
            new { text = "  root comment  " });
        Assert.Equal(HttpStatusCode.OK, rootResponse.StatusCode);
        var root = await ReadJsonAsync(rootResponse);
        var rootId = root.GetProperty("id").GetGuid();

        Assert.Equal(videoId, root.GetProperty("videoId").GetGuid());
        Assert.Equal(JsonValueKind.Null, root.GetProperty("parentCommentId").ValueKind);
        Assert.Equal(0, root.GetProperty("depth").GetInt32());
        Assert.Equal("root comment", root.GetProperty("text").GetString());
        Assert.False(root.GetProperty("isDeleted").GetBoolean());
        Assert.Equal(commenter.UserId, root.GetProperty("authorId").GetGuid());
        Assert.Equal("watchcommenter", root.GetProperty("authorName").GetString());
        Assert.Equal("watchcommenter", root.GetProperty("authorChannelName").GetString());
        Assert.Equal(await GetChannelIdAsync(client, commenter.AccessToken), root.GetProperty("authorChannelId").GetGuid());
        Assert.Equal(JsonValueKind.Null, root.GetProperty("authorAvatarUrl").ValueKind);
        Assert.False(root.GetProperty("isVideoAuthor").GetBoolean());
        Assert.Equal(0, root.GetProperty("repliesCount").GetInt32());
        Assert.Equal(0, root.GetProperty("likesCount").GetInt32());
        Assert.Equal(0, root.GetProperty("dislikesCount").GetInt32());
        Assert.Equal(JsonValueKind.Null, root.GetProperty("currentUserReaction").ValueKind);
        Assert.Equal(JsonValueKind.Null, root.GetProperty("updatedAt").ValueKind);
        Assert.True(root.GetProperty("createdAt").GetDateTime() > DateTime.UtcNow.AddMinutes(-5));

        // Ответ автора видео помечается isVideoAuthor.
        var ownerReplyResponse = await SendAuthorizedJsonAsync(
            client, HttpMethod.Post, $"/api/comments/{rootId}/replies", owner.AccessToken,
            new { text = "owner reply" });
        Assert.Equal(HttpStatusCode.OK, ownerReplyResponse.StatusCode);
        var ownerReply = await ReadJsonAsync(ownerReplyResponse);
        Assert.True(ownerReply.GetProperty("isVideoAuthor").GetBoolean());
        Assert.Equal(1, ownerReply.GetProperty("depth").GetInt32());
        Assert.Equal(rootId, ownerReply.GetProperty("parentCommentId").GetGuid());
        Assert.Equal(videoId, ownerReply.GetProperty("videoId").GetGuid());

        // Вложенность не ограничена: цепочка из 8 уровней, depth вычисляется по родителю.
        var currentParentId = ownerReply.GetProperty("id").GetGuid();
        for (var expectedDepth = 2; expectedDepth <= 8; expectedDepth++)
        {
            var replyResponse = await SendAuthorizedJsonAsync(
                client, HttpMethod.Post, $"/api/comments/{currentParentId}/replies", commenter.AccessToken,
                new { text = $"nested {expectedDepth}" });
            Assert.Equal(HttpStatusCode.OK, replyResponse.StatusCode);
            var reply = await ReadJsonAsync(replyResponse);
            Assert.Equal(expectedDepth, reply.GetProperty("depth").GetInt32());
            Assert.Equal(currentParentId, reply.GetProperty("parentCommentId").GetGuid());
            currentParentId = reply.GetProperty("id").GetGuid();
        }

        // Корневая выдача содержит только root; ответы — отдельной пагинацией.
        var roots = await GetJsonAsync(client, $"/api/videos/{videoId}/comments?sort=old", null);
        var rootItems = roots.GetProperty("items").EnumerateArray().ToList();
        Assert.Single(rootItems);
        Assert.Equal(rootId, rootItems[0].GetProperty("id").GetGuid());
        Assert.Equal(1, rootItems[0].GetProperty("repliesCount").GetInt32());
        Assert.Equal(1, roots.GetProperty("totalCount").GetInt32());

        var replies = await GetJsonAsync(client, $"/api/comments/{rootId}/replies", null);
        var replyItems = replies.GetProperty("items").EnumerateArray().ToList();
        Assert.Single(replyItems);
        Assert.Equal(ownerReply.GetProperty("id").GetGuid(), replyItems[0].GetProperty("id").GetGuid());
        Assert.Equal(1, replyItems[0].GetProperty("repliesCount").GetInt32());

        // Валидация.
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAuthorizedJsonAsync(
            client, HttpMethod.Post, $"/api/comments/{Guid.NewGuid()}/replies", commenter.AccessToken,
            new { text = "no parent" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAuthorizedJsonAsync(
            client, HttpMethod.Post, $"/api/comments/{rootId}/replies", commenter.AccessToken,
            new { text = "   " })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAuthorizedJsonAsync(
            client, HttpMethod.Post, $"/api/videos/{videoId}/comments", commenter.AccessToken,
            new { text = new string('x', 2001) })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedJsonAsync(
            client, HttpMethod.Post, $"/api/videos/{Guid.NewGuid()}/comments", commenter.AccessToken,
            new { text = "unknown video" })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync(
            $"/api/videos/{videoId}/comments", new { text = "anon" })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync(
            $"/api/comments/{rootId}/replies", new { text = "anon" })).StatusCode);

        // Приватное видео недоступно чужим, владельцу — доступно.
        var privateVideoId = await TestVideoSeeder.SeedVideoAsync(
            factory, owner.UserId, categoryId, visibility: VideoVisibility.Private);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedJsonAsync(
            client, HttpMethod.Post, $"/api/videos/{privateVideoId}/comments", commenter.AccessToken,
            new { text = "not allowed" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedAsync(
            client, HttpMethod.Get, $"/api/videos/{privateVideoId}/comments", commenter.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAuthorizedJsonAsync(
            client, HttpMethod.Post, $"/api/videos/{privateVideoId}/comments", owner.AccessToken,
            new { text = "owner comment" })).StatusCode);
    }

    [Fact]
    public async Task Comments_SortPopularAndCursorPagination()
    {
        await using var factory = new AuthApiFactory();
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "sortowner", "sortowner@example.com");
        var reactorA = await RegisterAsync(client, "sortreactora", "sortreactora@example.com");
        var reactorB = await RegisterAsync(client, "sortreactorb", "sortreactorb@example.com");
        var reactorC = await RegisterAsync(client, "sortreactorc", "sortreactorc@example.com");
        var categoryId = await CreateCategoryAsync(factory, "Sort category");
        var videoId = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId);

        var baseTime = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        var commentIds = new List<Guid>();
        for (var i = 0; i < 25; i++)
        {
            commentIds.Add(await AddCommentAsync(
                factory, owner.UserId, videoId, $"comment {i}", createdAt: baseTime.AddMinutes(i)));
        }

        // c0 — 1 лайк; c1 — 3 дизлайка; c2 — 2 ответа.
        await AddCommentReactionAsync(factory, commentIds[0], reactorA.UserId, isLike: true);
        await AddCommentReactionAsync(factory, commentIds[1], reactorA.UserId, isLike: false);
        await AddCommentReactionAsync(factory, commentIds[1], reactorB.UserId, isLike: false);
        await AddCommentReactionAsync(factory, commentIds[1], reactorC.UserId, isLike: false);
        await AddCommentAsync(factory, owner.UserId, videoId, "reply a", commentIds[2], depth: 1, createdAt: baseTime.AddMinutes(30));
        await AddCommentAsync(factory, owner.UserId, videoId, "reply b", commentIds[2], depth: 1, createdAt: baseTime.AddMinutes(31));

        // Два комментария с одинаковым временем — для проверки tie-breaker по Id.
        var tieTime = baseTime.AddHours(2);
        var tieA = await AddCommentAsync(factory, owner.UserId, videoId, "tie a", createdAt: tieTime);
        var tieB = await AddCommentAsync(factory, owner.UserId, videoId, "tie b", createdAt: tieTime);

        // По умолчанию — popular: вовлечённость (реакции + ответы), затем дата и Id.
        var firstPage = await GetJsonAsync(client, $"/api/videos/{videoId}/comments", null);
        var firstItems = firstPage.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(20, firstItems.Count);
        Assert.True(firstPage.GetProperty("hasMore").GetBoolean());
        var cursor = firstPage.GetProperty("nextCursor").GetString();
        Assert.False(string.IsNullOrWhiteSpace(cursor));
        Assert.Equal(27, firstPage.GetProperty("totalCount").GetInt32());
        Assert.Equal(commentIds[1], firstItems[0].GetProperty("id").GetGuid());
        Assert.Equal(3, firstItems[0].GetProperty("dislikesCount").GetInt32());
        Assert.Equal(commentIds[2], firstItems[1].GetProperty("id").GetGuid());
        Assert.Equal(2, firstItems[1].GetProperty("repliesCount").GetInt32());
        Assert.Equal(commentIds[0], firstItems[2].GetProperty("id").GetGuid());

        var secondPage = await GetJsonAsync(
            client, $"/api/videos/{videoId}/comments?cursor={Uri.EscapeDataString(cursor!)}", null);
        var secondItems = secondPage.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(7, secondItems.Count);
        Assert.False(secondPage.GetProperty("hasMore").GetBoolean());
        Assert.Equal(JsonValueKind.Null, secondPage.GetProperty("nextCursor").ValueKind);

        var popularIds = firstItems.Concat(secondItems).Select(item => item.GetProperty("id").GetGuid()).ToList();
        Assert.Equal(27, popularIds.Count);
        Assert.Equal(27, popularIds.Distinct().Count());

        var tieExpectedFirst = tieA.CompareTo(tieB) > 0 ? tieA : tieB;
        var tieExpectedSecond = tieExpectedFirst == tieA ? tieB : tieA;
        var tiePositions = popularIds
            .Select((id, index) => (id, index))
            .Where(entry => entry.id == tieA || entry.id == tieB)
            .OrderBy(entry => entry.index)
            .Select(entry => entry.id)
            .ToList();
        Assert.Equal(new[] { tieExpectedFirst, tieExpectedSecond }, tiePositions);

        // new: сначала самые новые, tie-breaker по Id desc.
        var newest = await GetJsonAsync(client, $"/api/videos/{videoId}/comments?sort=new", null);
        var newestItems = newest.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(tieExpectedFirst, newestItems[0].GetProperty("id").GetGuid());
        Assert.Equal(tieExpectedSecond, newestItems[1].GetProperty("id").GetGuid());
        Assert.Equal(commentIds[24], newestItems[2].GetProperty("id").GetGuid());

        // old: хронологически от старых.
        var oldest = await GetJsonAsync(client, $"/api/videos/{videoId}/comments?sort=old&limit=50", null);
        var oldestItems = oldest.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(27, oldestItems.Count);
        Assert.Equal(commentIds[0], oldestItems[0].GetProperty("id").GetGuid());
        Assert.Equal(commentIds[1], oldestItems[1].GetProperty("id").GetGuid());

        // Некорректные параметры и ограничение limit.
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAuthorizedAsync(
            client, HttpMethod.Get, $"/api/videos/{videoId}/comments?sort=unknown", null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAuthorizedAsync(
            client, HttpMethod.Get, $"/api/videos/{videoId}/comments?cursor=not-a-cursor", null)).StatusCode);
        var clamped = await GetJsonAsync(client, $"/api/videos/{videoId}/comments?limit=500", null);
        Assert.Equal(27, clamped.GetProperty("items").GetArrayLength());
        var defaultLimit = await GetJsonAsync(client, $"/api/videos/{videoId}/comments?limit=0", null);
        Assert.Equal(20, defaultLimit.GetProperty("items").GetArrayLength());
        Assert.True(defaultLimit.GetProperty("hasMore").GetBoolean());
    }

    [Fact]
    public async Task Replies_AreChronologicalAndPaginatedSeparately()
    {
        await using var factory = new AuthApiFactory();
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "repliesowner", "repliesowner@example.com");
        var categoryId = await CreateCategoryAsync(factory, "Replies category");
        var videoId = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId);
        var rootId = await CreateCommentAsync(client, owner.AccessToken, videoId, "root");

        var baseTime = new DateTime(2026, 2, 1, 10, 0, 0, DateTimeKind.Utc);
        var replyIds = new List<Guid>();
        for (var i = 0; i < 25; i++)
        {
            replyIds.Add(await AddCommentAsync(
                factory, owner.UserId, videoId, $"reply {i}", rootId, depth: 1, createdAt: baseTime.AddMinutes(i)));
        }

        // Ответ на ответ не входит в прямые ответы корня.
        await AddCommentAsync(factory, owner.UserId, videoId, "nested", replyIds[0], depth: 2, createdAt: baseTime.AddMinutes(40));

        var first = await GetJsonAsync(client, $"/api/comments/{rootId}/replies?limit=10", null);
        var firstItems = first.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(10, firstItems.Count);
        Assert.Equal(25, first.GetProperty("totalCount").GetInt32());
        Assert.True(first.GetProperty("hasMore").GetBoolean());
        Assert.Equal(replyIds.Take(10), firstItems.Select(item => item.GetProperty("id").GetGuid()));

        var second = await GetJsonAsync(
            client, $"/api/comments/{rootId}/replies?limit=10&cursor={Uri.EscapeDataString(first.GetProperty("nextCursor").GetString()!)}", null);
        var secondItems = second.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(replyIds.Skip(10).Take(10), secondItems.Select(item => item.GetProperty("id").GetGuid()));
        Assert.True(second.GetProperty("hasMore").GetBoolean());

        var third = await GetJsonAsync(
            client, $"/api/comments/{rootId}/replies?limit=10&cursor={Uri.EscapeDataString(second.GetProperty("nextCursor").GetString()!)}", null);
        var thirdItems = third.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(replyIds.Skip(20), thirdItems.Select(item => item.GetProperty("id").GetGuid()));
        Assert.False(third.GetProperty("hasMore").GetBoolean());

        var roots = await GetJsonAsync(client, $"/api/videos/{videoId}/comments?sort=old", null);
        var root = roots.GetProperty("items").EnumerateArray().Single();
        Assert.Equal(25, root.GetProperty("repliesCount").GetInt32());

        Assert.Equal(HttpStatusCode.BadRequest, (await SendAuthorizedAsync(
            client, HttpMethod.Get, $"/api/comments/{rootId}/replies?cursor=bad", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedAsync(
            client, HttpMethod.Get, $"/api/comments/{Guid.NewGuid()}/replies", null)).StatusCode);
    }

    [Fact]
    public async Task UpdateAndDelete_AuthorizationAndSoftDelete()
    {
        await using var factory = new AuthApiFactory();
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "edowner", "edowner@example.com");
        var commenter = await RegisterAsync(client, "edcommenter", "edcommenter@example.com");
        var viewer = await RegisterAsync(client, "edviewer", "edviewer@example.com");
        var categoryId = await CreateCategoryAsync(factory, "Edit category");
        var videoId = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId);

        var rootId = await CreateCommentAsync(client, commenter.AccessToken, videoId, "original");
        var replyId = await CreateReplyAsync(client, owner.AccessToken, rootId, "reply");
        var reaction = await SendAuthorizedJsonAsync(
            client, HttpMethod.Put, $"/api/comments/{rootId}/reaction", viewer.AccessToken, new { isLike = true });
        Assert.Equal(HttpStatusCode.OK, reaction.StatusCode);

        // Редактирование: только автор, чужой не отличает от несуществующего.
        var foreignUpdate = await SendAuthorizedJsonAsync(
            client, HttpMethod.Put, $"/api/comments/{rootId}", viewer.AccessToken, new { text = "hacked" });
        Assert.Equal(HttpStatusCode.NotFound, foreignUpdate.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedJsonAsync(
            client, HttpMethod.Put, $"/api/comments/{Guid.NewGuid()}", commenter.AccessToken, new { text = "x" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAuthorizedJsonAsync(
            client, HttpMethod.Put, $"/api/comments/{rootId}", commenter.AccessToken, new { text = "   " })).StatusCode);

        var updateResponse = await SendAuthorizedJsonAsync(
            client, HttpMethod.Put, $"/api/comments/{rootId}", commenter.AccessToken, new { text = "  updated  " });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await ReadJsonAsync(updateResponse);
        Assert.Equal("updated", updated.GetProperty("text").GetString());
        Assert.Equal(JsonValueKind.String, updated.GetProperty("updatedAt").ValueKind);
        Assert.Equal(1, updated.GetProperty("repliesCount").GetInt32());
        Assert.Equal(1, updated.GetProperty("likesCount").GetInt32());

        // Мягкое удаление: чужой — 404.
        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedAsync(
            client, HttpMethod.Delete, $"/api/comments/{rootId}", viewer.AccessToken)).StatusCode);

        var deleteResponse = await SendAuthorizedAsync(
            client, HttpMethod.Delete, $"/api/comments/{rootId}", commenter.AccessToken);
        Assert.Equal(HttpStatusCode.OK, deleteResponse.StatusCode);
        var deleted = await ReadJsonAsync(deleteResponse);
        Assert.True(deleted.GetProperty("isDeleted").GetBoolean());
        Assert.Equal(string.Empty, deleted.GetProperty("text").GetString());
        Assert.Equal(1, deleted.GetProperty("repliesCount").GetInt32());
        Assert.Equal(0, deleted.GetProperty("likesCount").GetInt32());
        Assert.Equal(0, deleted.GetProperty("dislikesCount").GetInt32());
        Assert.Equal(JsonValueKind.String, deleted.GetProperty("updatedAt").ValueKind);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var stored = await db.Comments.SingleAsync(c => c.Id == rootId);
            Assert.True(stored.IsDeleted);
            Assert.Equal(string.Empty, stored.Text);
            Assert.True(await db.Comments.AnyAsync(c => c.Id == replyId));
            Assert.False(await db.CommentReactions.AnyAsync(r => r.CommentId == rootId));
        }

        // API возвращает состояние удалённого комментария и сохраняет ветку ответов.
        var roots = await GetJsonAsync(client, $"/api/videos/{videoId}/comments?sort=old", null);
        var root = roots.GetProperty("items").EnumerateArray().Single();
        Assert.True(root.GetProperty("isDeleted").GetBoolean());
        Assert.Equal(string.Empty, root.GetProperty("text").GetString());
        Assert.Equal(1, root.GetProperty("repliesCount").GetInt32());
        Assert.Equal(0, roots.GetProperty("totalCount").GetInt32());

        var replies = await GetJsonAsync(client, $"/api/comments/{rootId}/replies", null);
        Assert.Single(replies.GetProperty("items").EnumerateArray());
        Assert.Equal(1, replies.GetProperty("totalCount").GetInt32());

        // Удалённый комментарий нельзя редактировать, комментировать или лайкать.
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAuthorizedJsonAsync(
            client, HttpMethod.Put, $"/api/comments/{rootId}", commenter.AccessToken, new { text = "again" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAuthorizedJsonAsync(
            client, HttpMethod.Post, $"/api/comments/{rootId}/replies", viewer.AccessToken, new { text = "reply to deleted" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedJsonAsync(
            client, HttpMethod.Put, $"/api/comments/{rootId}/reaction", viewer.AccessToken, new { isLike = true })).StatusCode);

        // Повторное удаление идемпотентно.
        var deleteAgain = await SendAuthorizedAsync(
            client, HttpMethod.Delete, $"/api/comments/{rootId}", commenter.AccessToken);
        Assert.Equal(HttpStatusCode.OK, deleteAgain.StatusCode);
        Assert.True((await ReadJsonAsync(deleteAgain)).GetProperty("isDeleted").GetBoolean());

        // Удаление ответа автором уменьшает repliesCount корня.
        Assert.Equal(HttpStatusCode.OK, (await SendAuthorizedAsync(
            client, HttpMethod.Delete, $"/api/comments/{replyId}", owner.AccessToken)).StatusCode);
        var rootsAfter = await GetJsonAsync(client, $"/api/videos/{videoId}/comments?sort=old", null);
        Assert.Equal(0, rootsAfter.GetProperty("items").EnumerateArray().Single().GetProperty("repliesCount").GetInt32());
    }

    [Fact]
    public async Task Comments_Privacy_HiddenAuthorsAndAvatarNormalization()
    {
        await using var factory = new AuthApiFactory();
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "privowner", "privowner@example.com");
        var commenter = await RegisterAsync(client, "privcommenter", "privcommenter@example.com");
        var viewer = await RegisterAsync(client, "privviewer", "privviewer@example.com");
        var categoryId = await CreateCategoryAsync(factory, "Privacy category");
        var videoId = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId);

        var hiddenCommentId = await CreateCommentAsync(client, commenter.AccessToken, videoId, "hidden author comment");
        var visibleCommentId = await CreateCommentAsync(client, viewer.AccessToken, videoId, "visible comment");

        // Legacy-аватар приводится к публичному маршруту.
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var user = await db.User.SingleAsync(u => u.Id == commenter.UserId);
            user.AvatarUrl = "/api/users/me/avatar?v=7";
            await db.SaveChangesAsync();
        }

        var beforeHide = await GetJsonAsync(client, $"/api/videos/{videoId}/comments?sort=old", null);
        var commenterItem = beforeHide.GetProperty("items").EnumerateArray()
            .Single(item => item.GetProperty("id").GetGuid() == hiddenCommentId);
        Assert.Equal($"/api/users/{commenter.UserId}/avatar?v=7", commenterItem.GetProperty("authorAvatarUrl").GetString());
        var commenterChannelId = await GetChannelIdAsync(client, commenter.AccessToken);
        Assert.Equal(commenterChannelId, commenterItem.GetProperty("authorChannelId").GetGuid());

        // Скрытый профиль автора комментария скрывает его комментарии от других, но не от него самого.
        var hide = await SendAuthorizedJsonAsync(
            client, HttpMethod.Put, "/api/users/me/privacy", commenter.AccessToken, new { isProfilePublic = false });
        Assert.Equal(HttpStatusCode.OK, hide.StatusCode);

        foreach (var token in new[] { null, viewer.AccessToken, owner.AccessToken })
        {
            var page = await GetJsonAsync(client, $"/api/videos/{videoId}/comments?sort=old", token);
            var ids = page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetGuid()).ToList();
            Assert.DoesNotContain(hiddenCommentId, ids);
            Assert.Contains(visibleCommentId, ids);
        }

        var ownView = await GetJsonAsync(client, $"/api/videos/{videoId}/comments?sort=old", commenter.AccessToken);
        var ownComment = ownView.GetProperty("items").EnumerateArray()
            .Single(item => item.GetProperty("id").GetGuid() == hiddenCommentId);
        Assert.Equal(commenterChannelId, ownComment.GetProperty("authorChannelId").GetGuid());

        // Ответить на комментарий скрытого автора чужой не может.
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAuthorizedJsonAsync(
            client, HttpMethod.Post, $"/api/comments/{hiddenCommentId}/replies", viewer.AccessToken,
            new { text = "reply to hidden" })).StatusCode);

        // Скрытый профиль автора видео делает страницу комментариев недоступной чужим.
        var hideOwner = await SendAuthorizedJsonAsync(
            client, HttpMethod.Put, "/api/users/me/privacy", owner.AccessToken, new { isProfilePublic = false });
        Assert.Equal(HttpStatusCode.OK, hideOwner.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedAsync(
            client, HttpMethod.Get, $"/api/videos/{videoId}/comments", viewer.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedAsync(
            client, HttpMethod.Get, $"/api/videos/{videoId}/comments", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAuthorizedAsync(
            client, HttpMethod.Get, $"/api/videos/{videoId}/comments", owner.AccessToken)).StatusCode);
    }

    [Fact]
    public async Task DeleteVideo_CleansCommentsReactionsAndCommentReactions()
    {
        await using var factory = new AuthApiFactory();
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "delvidowner", "delvidowner@example.com");
        var viewer = await RegisterAsync(client, "delvidviewer", "delvidviewer@example.com");
        var categoryId = await CreateCategoryAsync(factory, "Delete video category");
        var videoId = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId);

        var rootId = await CreateCommentAsync(client, viewer.AccessToken, videoId, "root");
        var replyId = await CreateReplyAsync(client, owner.AccessToken, rootId, "reply");
        await SendAuthorizedJsonAsync(
            client, HttpMethod.Put, $"/api/comments/{rootId}/reaction", viewer.AccessToken, new { isLike = true });
        await SendAuthorizedJsonAsync(
            client, HttpMethod.Put, $"/api/comments/{replyId}/reaction", viewer.AccessToken, new { isLike = false });
        await AddVideoReactionAsync(factory, videoId, viewer.UserId, isLike: true);

        var deleteResponse = await SendAuthorizedAsync(
            client, HttpMethod.Delete, $"/api/videos/my/{videoId}", owner.AccessToken);
        Assert.Equal(HttpStatusCode.OK, deleteResponse.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            Assert.False(await db.Videos.AnyAsync(v => v.Id == videoId));
            Assert.False(await db.Comments.AnyAsync(c => c.VideoId == videoId));
            Assert.False(await db.CommentReactions.AnyAsync(r => r.CommentId == rootId || r.CommentId == replyId));
            Assert.False(await db.VideoReactions.AnyAsync(r => r.VideoId == videoId));
        }
    }

    [Fact]
    public async Task DeleteAccount_CleansCommentBranchesReactionsAndSubscriptions()
    {
        await using var factory = new AuthApiFactory();
        using var client = CreateClient(factory);

        var owner1 = await RegisterAsync(client, "accowner1", "accowner1@example.com");
        var owner2 = await RegisterAsync(client, "accowner2", "accowner2@example.com");
        var leaving = await RegisterAsync(client, "accleaving", "accleaving@example.com");
        var other = await RegisterAsync(client, "accother", "accother@example.com");
        var categoryId = await CreateCategoryAsync(factory, "Account category");

        var video1 = await TestVideoSeeder.SeedVideoAsync(factory, owner1.UserId, categoryId);
        var video2 = await TestVideoSeeder.SeedVideoAsync(factory, owner2.UserId, categoryId);
        var channel1 = await GetChannelIdAsync(client, owner1.AccessToken);

        // Подписка уходящего на чужой канал и подписка другого на тот же канал.
        Assert.Equal(HttpStatusCode.OK, (await SendAuthorizedAsync(
            client, HttpMethod.Post, $"/api/channels/{channel1}/subscription", leaving.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAuthorizedAsync(
            client, HttpMethod.Post, $"/api/channels/{channel1}/subscription", other.AccessToken)).StatusCode);

        // Комментарий уходящего к видео owner2 и ветка ответов других пользователей.
        var leavingRootId = await CreateCommentAsync(client, leaving.AccessToken, video2, "leaving root");
        var owner2ReplyId = await CreateReplyAsync(client, owner2.AccessToken, leavingRootId, "owner2 reply");
        var otherReplyId = await CreateReplyAsync(client, other.AccessToken, leavingRootId, "other reply");
        var nestedReplyId = await CreateReplyAsync(client, leaving.AccessToken, owner2ReplyId, "leaving nested");

        // Реакции: other лайкнул root уходящего; уходящий лайкнул комментарий owner2 на своём видео.
        await AddCommentReactionAsync(factory, leavingRootId, other.UserId, isLike: true);
        var owner2CommentId = await CreateCommentAsync(client, owner2.AccessToken, video2, "owner2 own comment");
        await AddCommentReactionAsync(factory, owner2CommentId, leaving.UserId, isLike: true);
        await AddVideoReactionAsync(factory, video2, leaving.UserId, isLike: false);

        var deleteResponse = await SendAuthorizedJsonAsync(
            client, HttpMethod.Delete, "/api/users/me/account", leaving.AccessToken,
            new { password = Password, confirmation = "DELETE" });
        Assert.Equal(HttpStatusCode.OK, deleteResponse.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            // Ветка уходящего удалена целиком (включая ответы других пользователей и реакции).
            Assert.False(await db.Comments.AnyAsync(c => c.Id == leavingRootId));
            Assert.False(await db.Comments.AnyAsync(c => c.Id == owner2ReplyId));
            Assert.False(await db.Comments.AnyAsync(c => c.Id == otherReplyId));
            Assert.False(await db.Comments.AnyAsync(c => c.Id == nestedReplyId));
            Assert.False(await db.CommentReactions.AnyAsync(r =>
                r.CommentId == leavingRootId || r.CommentId == owner2ReplyId || r.CommentId == otherReplyId || r.CommentId == nestedReplyId));

            // Реакции уходящего на чужие комментарии/видео и его подписки удалены.
            Assert.False(await db.CommentReactions.AnyAsync(r => r.UserId == leaving.UserId));
            Assert.False(await db.VideoReactions.AnyAsync(r => r.UserId == leaving.UserId));
            Assert.False(await db.ChannelSubscriptions.AnyAsync(s => s.UserId == leaving.UserId));

            // Чужие данные не пострадали.
            Assert.True(await db.Comments.AnyAsync(c => c.Id == owner2CommentId));
            Assert.True(await db.ChannelSubscriptions.AnyAsync(s => s.UserId == other.UserId && s.ChannelId == channel1));
            Assert.True(await db.Videos.AnyAsync(v => v.Id == video1));
            Assert.True(await db.Videos.AnyAsync(v => v.Id == video2));
        }
    }
}
