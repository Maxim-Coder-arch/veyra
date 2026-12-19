using System.Net;
using System.Text.Json;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static Backend.Tests.WatchTestSupport;

namespace Backend.Tests;

public class CommentReactionsFlowTests
{
    [Fact]
    public async Task Reaction_SetToggleRemove_CountsAndCurrentUserReaction()
    {
        await using var factory = new AuthApiFactory();
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "rxnowner", "rxnowner@example.com");
        var commenter = await RegisterAsync(client, "rxncommenter", "rxncommenter@example.com");
        var reactor = await RegisterAsync(client, "rxnreactor", "rxnreactor@example.com");
        var categoryId = await CreateCategoryAsync(factory, "Reaction category");
        var videoId = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId);
        var commentId = await CreateCommentAsync(client, commenter.AccessToken, videoId, "comment");

        // 401 без авторизации.
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAuthorizedJsonAsync(
            client, HttpMethod.Put, $"/api/comments/{commentId}/reaction", null, new { isLike = true })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAuthorizedAsync(
            client, HttpMethod.Delete, $"/api/comments/{commentId}/reaction", null)).StatusCode);

        // Некорректные данные.
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAuthorizedJsonAsync(
            client, HttpMethod.Put, $"/api/comments/{commentId}/reaction", reactor.AccessToken, new { })).StatusCode);

        // Лайк, повторный лайк (идемпотентно), переключение на дизлайк.
        var like = await SendAuthorizedJsonAsync(
            client, HttpMethod.Put, $"/api/comments/{commentId}/reaction", reactor.AccessToken, new { isLike = true });
        Assert.Equal(HttpStatusCode.OK, like.StatusCode);
        var likeBody = await ReadJsonAsync(like);
        Assert.Equal(commentId, likeBody.GetProperty("commentId").GetGuid());
        Assert.True(likeBody.GetProperty("isLike").GetBoolean());
        Assert.Equal(1, likeBody.GetProperty("likesCount").GetInt32());
        Assert.Equal(0, likeBody.GetProperty("dislikesCount").GetInt32());

        var likeAgain = await SendAuthorizedJsonAsync(
            client, HttpMethod.Put, $"/api/comments/{commentId}/reaction", reactor.AccessToken, new { isLike = true });
        Assert.Equal(HttpStatusCode.OK, likeAgain.StatusCode);
        Assert.Equal(1, (await ReadJsonAsync(likeAgain)).GetProperty("likesCount").GetInt32());

        var dislike = await SendAuthorizedJsonAsync(
            client, HttpMethod.Put, $"/api/comments/{commentId}/reaction", reactor.AccessToken, new { isLike = false });
        Assert.Equal(HttpStatusCode.OK, dislike.StatusCode);
        var dislikeBody = await ReadJsonAsync(dislike);
        Assert.False(dislikeBody.GetProperty("isLike").GetBoolean());
        Assert.Equal(0, dislikeBody.GetProperty("likesCount").GetInt32());
        Assert.Equal(1, dislikeBody.GetProperty("dislikesCount").GetInt32());

        // Второй пользователь ставит лайк — счётчики суммируются.
        var second = await SendAuthorizedJsonAsync(
            client, HttpMethod.Put, $"/api/comments/{commentId}/reaction", owner.AccessToken, new { isLike = true });
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        var secondBody = await ReadJsonAsync(second);
        Assert.Equal(1, secondBody.GetProperty("likesCount").GetInt32());
        Assert.Equal(1, secondBody.GetProperty("dislikesCount").GetInt32());

        // CurrentUserReaction: для реактора — его выбор, для анонима и остальных — null.
        var reactorView = await GetJsonAsync(client, $"/api/videos/{videoId}/comments?sort=old", reactor.AccessToken);
        var reactorItem = reactorView.GetProperty("items").EnumerateArray().Single();
        Assert.False(reactorItem.GetProperty("currentUserReaction").GetBoolean());
        Assert.Equal(1, reactorItem.GetProperty("likesCount").GetInt32());
        Assert.Equal(1, reactorItem.GetProperty("dislikesCount").GetInt32());

        var ownerView = await GetJsonAsync(client, $"/api/videos/{videoId}/comments?sort=old", owner.AccessToken);
        Assert.True(ownerView.GetProperty("items").EnumerateArray().Single().GetProperty("currentUserReaction").GetBoolean());

        var anonymousView = await GetJsonAsync(client, $"/api/videos/{videoId}/comments?sort=old", null);
        Assert.Equal(JsonValueKind.Null,
            anonymousView.GetProperty("items").EnumerateArray().Single().GetProperty("currentUserReaction").ValueKind);

        var commenterView = await GetJsonAsync(client, $"/api/videos/{videoId}/comments?sort=old", commenter.AccessToken);
        Assert.Equal(JsonValueKind.Null,
            commenterView.GetProperty("items").EnumerateArray().Single().GetProperty("currentUserReaction").ValueKind);

        // Снятие реакции (идемпотентно).
        var remove = await SendAuthorizedAsync(
            client, HttpMethod.Delete, $"/api/comments/{commentId}/reaction", reactor.AccessToken);
        Assert.Equal(HttpStatusCode.OK, remove.StatusCode);
        var removeBody = await ReadJsonAsync(remove);
        Assert.Equal(JsonValueKind.Null, removeBody.GetProperty("isLike").ValueKind);
        Assert.Equal(1, removeBody.GetProperty("likesCount").GetInt32());
        Assert.Equal(0, removeBody.GetProperty("dislikesCount").GetInt32());

        var removeAgain = await SendAuthorizedAsync(
            client, HttpMethod.Delete, $"/api/comments/{commentId}/reaction", reactor.AccessToken);
        Assert.Equal(HttpStatusCode.OK, removeAgain.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            Assert.Equal(1, await db.CommentReactions.CountAsync(r => r.CommentId == commentId));
            Assert.True(await db.CommentReactions.AnyAsync(r => r.CommentId == commentId && r.UserId == owner.UserId && r.IsLike));
        }
    }

    [Fact]
    public async Task Reaction_RejectsDeletedUnavailableAndHiddenComments()
    {
        await using var factory = new AuthApiFactory();
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "rxn2owner", "rxn2owner@example.com");
        var commenter = await RegisterAsync(client, "rxn2commenter", "rxn2commenter@example.com");
        var reactor = await RegisterAsync(client, "rxn2reactor", "rxn2reactor@example.com");
        var categoryId = await CreateCategoryAsync(factory, "Reaction access category");

        var publicVideo = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId);
        var privateVideo = await TestVideoSeeder.SeedVideoAsync(
            factory, owner.UserId, categoryId, visibility: VideoVisibility.Private);

        var publicComment = await CreateCommentAsync(client, commenter.AccessToken, publicVideo, "public");
        var privateComment = await CreateCommentAsync(client, owner.AccessToken, privateVideo, "private");

        // Несуществующий комментарий.
        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedJsonAsync(
            client, HttpMethod.Put, $"/api/comments/{Guid.NewGuid()}/reaction", reactor.AccessToken,
            new { isLike = true })).StatusCode);

        // Недоступное приватное видео: чужому — 404, владельцу — 200.
        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedJsonAsync(
            client, HttpMethod.Put, $"/api/comments/{privateComment}/reaction", reactor.AccessToken,
            new { isLike = true })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAuthorizedJsonAsync(
            client, HttpMethod.Put, $"/api/comments/{privateComment}/reaction", owner.AccessToken,
            new { isLike = true })).StatusCode);

        // Удалённый комментарий: реакция запрещена.
        Assert.Equal(HttpStatusCode.OK, (await SendAuthorizedAsync(
            client, HttpMethod.Delete, $"/api/comments/{publicComment}", commenter.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedJsonAsync(
            client, HttpMethod.Put, $"/api/comments/{publicComment}/reaction", reactor.AccessToken,
            new { isLike = true })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedAsync(
            client, HttpMethod.Delete, $"/api/comments/{publicComment}/reaction", reactor.AccessToken)).StatusCode);

        // Комментарий автора со скрытым профилем недоступен другим.
        var hiddenComment = await CreateCommentAsync(client, commenter.AccessToken, publicVideo, "hidden later");
        var hide = await SendAuthorizedJsonAsync(
            client, HttpMethod.Put, "/api/users/me/privacy", commenter.AccessToken, new { isProfilePublic = false });
        Assert.Equal(HttpStatusCode.OK, hide.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedJsonAsync(
            client, HttpMethod.Put, $"/api/comments/{hiddenComment}/reaction", reactor.AccessToken,
            new { isLike = true })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAuthorizedJsonAsync(
            client, HttpMethod.Put, $"/api/comments/{hiddenComment}/reaction", commenter.AccessToken,
            new { isLike = true })).StatusCode);
    }

    [Fact]
    public async Task CommentReaction_DoesNotAffectVideoReaction()
    {
        await using var factory = new AuthApiFactory();
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "rxnisoowner", "rxnisoowner@example.com");
        var reactor = await RegisterAsync(client, "rxnisoreactor", "rxnisoreactor@example.com");
        var categoryId = await CreateCategoryAsync(factory, "Isolation category");
        var videoId = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId);
        var commentId = await CreateCommentAsync(client, owner.AccessToken, videoId, "comment");

        Assert.Equal(HttpStatusCode.OK, (await SendAuthorizedJsonAsync(
            client, HttpMethod.Put, $"/api/comments/{commentId}/reaction", reactor.AccessToken, new { isLike = true })).StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            Assert.True(await db.CommentReactions.AnyAsync(r => r.CommentId == commentId && r.UserId == reactor.UserId));
            Assert.False(await db.VideoReactions.AnyAsync(r => r.VideoId == videoId && r.UserId == reactor.UserId));
        }

        var watch = await GetJsonAsync(client, $"/api/videos/{videoId}/watch", reactor.AccessToken);
        Assert.Equal(0, watch.GetProperty("likesCount").GetInt32());
        Assert.Equal(JsonValueKind.Null, watch.GetProperty("currentUserReaction").ValueKind);
    }
}
