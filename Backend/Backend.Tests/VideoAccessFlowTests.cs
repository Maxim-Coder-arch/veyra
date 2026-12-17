using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Backend.Tests;

public class VideoAccessFlowTests
{
    private const string Password = "StrongPassword123456";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task VideoAccess_DependsOnStatusVisibilityAndAuthorPrivacy()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = false
        });

        var owner = await RegisterAsync(client, "accessowner", "accessowner@example.com");
        var viewer = await RegisterAsync(client, "accessviewer", "accessviewer@example.com");

        var categoryId = Guid.NewGuid();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.Categories.Add(new Category { Id = categoryId, Name = "Access category" });
            await db.SaveChangesAsync();
        }

        var publicReady = await CreateVideoAsync(client, owner.AccessToken, categoryId);
        var unlistedReady = await CreateVideoAsync(client, owner.AccessToken, categoryId);
        var privateReady = await CreateVideoAsync(client, owner.AccessToken, categoryId);
        var processingPublic = await CreateVideoAsync(client, owner.AccessToken, categoryId);
        var failedPublic = await CreateVideoAsync(client, owner.AccessToken, categoryId);
        var uploadingPublic = await CreateVideoAsync(client, owner.AccessToken, categoryId);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await SetVideoStateAsync(db, unlistedReady, VideoStatus.Ready, VideoVisibility.Unlisted);
            await SetVideoStateAsync(db, privateReady, VideoStatus.Ready, VideoVisibility.Private);
            await SetVideoStateAsync(db, processingPublic, VideoStatus.Processing, VideoVisibility.Public);
            await SetVideoStateAsync(db, failedPublic, VideoStatus.Failed, VideoVisibility.Public);
            await SetVideoStateAsync(db, uploadingPublic, VideoStatus.Uploading, VideoVisibility.Public);
            await db.SaveChangesAsync();
        }

        // Общая выдача: только Ready + Public, даже для владельца.
        foreach (var token in new[] { null, viewer.AccessToken, owner.AccessToken })
        {
            var feed = await GetVideoListAsync(client, token);
            Assert.Contains(feed.EnumerateArray(), v => v.GetProperty("id").GetGuid() == publicReady);
            Assert.DoesNotContain(feed.EnumerateArray(), v => v.GetProperty("id").GetGuid() == unlistedReady);
            Assert.DoesNotContain(feed.EnumerateArray(), v => v.GetProperty("id").GetGuid() == privateReady);
            Assert.DoesNotContain(feed.EnumerateArray(), v => v.GetProperty("id").GetGuid() == processingPublic);
            Assert.DoesNotContain(feed.EnumerateArray(), v => v.GetProperty("id").GetGuid() == failedPublic);
            Assert.DoesNotContain(feed.EnumerateArray(), v => v.GetProperty("id").GetGuid() == uploadingPublic);
        }

        // Ready + Public и Ready + Unlisted доступны по прямой ссылке всем.
        foreach (var videoId in new[] { publicReady, unlistedReady })
        {
            Assert.Equal(HttpStatusCode.OK, (await GetVideoAsync(client, videoId, null)).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await GetVideoAsync(client, videoId, viewer.AccessToken)).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await GetVideoAsync(client, videoId, owner.AccessToken)).StatusCode);
        }

        // Private и неготовые статусы доступны только владельцу.
        foreach (var videoId in new[] { privateReady, processingPublic, failedPublic, uploadingPublic })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await GetVideoAsync(client, videoId, null)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await GetVideoAsync(client, videoId, viewer.AccessToken)).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await GetVideoAsync(client, videoId, owner.AccessToken)).StatusCode);
        }

        // Приватность профиля автора сохраняется: скрытый профиль скрывает его видео от других.
        var hideProfile = await SendAuthorizedJsonAsync(client, HttpMethod.Put, "/api/users/me/privacy",
            owner.AccessToken, new { isProfilePublic = false });
        Assert.Equal(HttpStatusCode.OK, hideProfile.StatusCode);

        foreach (var videoId in new[] { publicReady, unlistedReady })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await GetVideoAsync(client, videoId, null)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await GetVideoAsync(client, videoId, viewer.AccessToken)).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await GetVideoAsync(client, videoId, owner.AccessToken)).StatusCode);
        }

        var hiddenFeedForViewer = await GetVideoListAsync(client, viewer.AccessToken);
        Assert.DoesNotContain(hiddenFeedForViewer.EnumerateArray(), v => v.GetProperty("id").GetGuid() == publicReady);
        var hiddenFeedForOwner = await GetVideoListAsync(client, owner.AccessToken);
        Assert.Contains(hiddenFeedForOwner.EnumerateArray(), v => v.GetProperty("id").GetGuid() == publicReady);
    }

    [Fact]
    public async Task Comments_RepliesComputeDepth_AndRejectInvalidParents()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = false
        });

        var owner = await RegisterAsync(client, "commentowner", "commentowner@example.com");
        var commenter = await RegisterAsync(client, "commentauthor", "commentauthor@example.com");

        var categoryId = Guid.NewGuid();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.Categories.Add(new Category { Id = categoryId, Name = "Comments category" });
            await db.SaveChangesAsync();
        }

        var videoA = await CreateVideoAsync(client, owner.AccessToken, categoryId);
        var videoB = await CreateVideoAsync(client, owner.AccessToken, categoryId);

        // Корневой комментарий: клиентский depth игнорируется.
        var rootResponse = await SendAuthorizedJsonAsync(client, HttpMethod.Post, "/api/comment",
            commenter.AccessToken, new { videoId = videoA, text = "root", depth = 99 });
        Assert.Equal(HttpStatusCode.OK, rootResponse.StatusCode);
        var root = await rootResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        var rootId = root.GetProperty("id").GetGuid();
        Assert.Equal(0, root.GetProperty("depth").GetInt32());
        Assert.Equal(JsonValueKind.Null, root.GetProperty("parentCommentId").ValueKind);

        // Цепочка ответов до MaxDepth: глубина вычисляется по родителю.
        var currentParentId = rootId;
        for (var expectedDepth = 1; expectedDepth <= Comment.MaxDepth; expectedDepth++)
        {
            var replyResponse = await SendAuthorizedJsonAsync(client, HttpMethod.Post, "/api/comment",
                commenter.AccessToken, new
                {
                    videoId = videoA,
                    parentCommentId = currentParentId,
                    text = $"reply {expectedDepth}",
                    depth = 99
                });
            Assert.Equal(HttpStatusCode.OK, replyResponse.StatusCode);
            var reply = await replyResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
            Assert.Equal(expectedDepth, reply.GetProperty("depth").GetInt32());
            Assert.Equal(currentParentId, reply.GetProperty("parentCommentId").GetGuid());
            currentParentId = reply.GetProperty("id").GetGuid();
        }

        // Глубже MaxDepth — запрещено.
        var tooDeep = await SendAuthorizedJsonAsync(client, HttpMethod.Post, "/api/comment",
            commenter.AccessToken, new
            {
                videoId = videoA,
                parentCommentId = currentParentId,
                text = "too deep"
            });
        Assert.Equal(HttpStatusCode.BadRequest, tooDeep.StatusCode);

        // Ответ с родителем из другого видео — запрещено.
        var wrongVideoParent = await SendAuthorizedJsonAsync(client, HttpMethod.Post, "/api/comment",
            commenter.AccessToken, new
            {
                videoId = videoB,
                parentCommentId = rootId,
                text = "wrong video"
            });
        Assert.Equal(HttpStatusCode.BadRequest, wrongVideoParent.StatusCode);

        // Несуществующий и пустой родитель — запрещено.
        var unknownParent = await SendAuthorizedJsonAsync(client, HttpMethod.Post, "/api/comment",
            commenter.AccessToken, new
            {
                videoId = videoA,
                parentCommentId = Guid.NewGuid(),
                text = "unknown parent"
            });
        Assert.Equal(HttpStatusCode.BadRequest, unknownParent.StatusCode);

        var emptyParent = await SendAuthorizedJsonAsync(client, HttpMethod.Post, "/api/comment",
            commenter.AccessToken, new
            {
                videoId = videoA,
                parentCommentId = Guid.Empty,
                text = "empty parent"
            });
        Assert.Equal(HttpStatusCode.BadRequest, emptyParent.StatusCode);

        // Комментарий к несуществующему видео — 404.
        var unknownVideo = await SendAuthorizedJsonAsync(client, HttpMethod.Post, "/api/comment",
            commenter.AccessToken, new { videoId = Guid.NewGuid(), text = "unknown video" });
        Assert.Equal(HttpStatusCode.NotFound, unknownVideo.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var stored = await db.Comments.Where(c => c.VideoId == videoA).ToListAsync();
            Assert.Equal(Comment.MaxDepth + 1, stored.Count);
            Assert.All(stored, c => Assert.InRange(c.Depth, 0, Comment.MaxDepth));
            Assert.Single(stored, c => c.Depth == 0 && c.ParentCommentId == null);
            Assert.False(await db.Comments.AnyAsync(c => c.VideoId == videoB));
        }

        var listResponse = await client.GetAsync("/api/comment");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var list = (await listResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions))
            .EnumerateArray().ToList();
        Assert.Contains(list, c => c.GetProperty("id").GetGuid() == rootId
                                   && c.GetProperty("depth").GetInt32() == 0
                                   && c.GetProperty("parentCommentId").ValueKind == JsonValueKind.Null);
        Assert.Contains(list, c => c.GetProperty("parentCommentId").ValueKind == JsonValueKind.String
                                   && c.GetProperty("depth").GetInt32() >= 1);
    }

    [Fact]
    public async Task CommentsAndReactions_RespectVideoStatusAndVisibility()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = false
        });

        var owner = await RegisterAsync(client, "crwowner", "crwowner@example.com");
        var viewer = await RegisterAsync(client, "crwviewer", "crwviewer@example.com");

        var categoryId = Guid.NewGuid();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.Categories.Add(new Category { Id = categoryId, Name = "CRW category" });
            await db.SaveChangesAsync();
        }

        var publicReady = await CreateVideoAsync(client, owner.AccessToken, categoryId);
        var unlistedReady = await CreateVideoAsync(client, owner.AccessToken, categoryId);
        var privateReady = await CreateVideoAsync(client, owner.AccessToken, categoryId);
        var processingPublic = await CreateVideoAsync(client, owner.AccessToken, categoryId);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await SetVideoStateAsync(db, unlistedReady, VideoStatus.Ready, VideoVisibility.Unlisted);
            await SetVideoStateAsync(db, privateReady, VideoStatus.Ready, VideoVisibility.Private);
            await SetVideoStateAsync(db, processingPublic, VideoStatus.Processing, VideoVisibility.Public);
            await db.SaveChangesAsync();
        }

        // Комментарии: Public/Unlisted + Ready — можно всем авторизованным.
        Assert.Equal(HttpStatusCode.OK, (await CreateCommentAsync(client, viewer.AccessToken,
            publicReady, "viewer on public")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await CreateCommentAsync(client, viewer.AccessToken,
            unlistedReady, "viewer on unlisted")).StatusCode);

        // Private и неготовые статусы: другим нельзя, владельцу можно.
        Assert.Equal(HttpStatusCode.NotFound, (await CreateCommentAsync(client, viewer.AccessToken,
            privateReady, "viewer on private")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await CreateCommentAsync(client, viewer.AccessToken,
            processingPublic, "viewer on processing")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await CreateCommentAsync(client, owner.AccessToken,
            privateReady, "owner on private")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await CreateCommentAsync(client, owner.AccessToken,
            processingPublic, "owner on processing")).StatusCode);

        // Реакции: аналогичные правила доступа.
        Assert.Equal(HttpStatusCode.Created, (await CreateReactionAsync(client, viewer.AccessToken,
            unlistedReady, true)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await CreateReactionAsync(client, viewer.AccessToken,
            publicReady, true)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await CreateReactionAsync(client, viewer.AccessToken,
            privateReady, true)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await CreateReactionAsync(client, viewer.AccessToken,
            processingPublic, true)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await CreateReactionAsync(client, owner.AccessToken,
            privateReady, true)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await CreateReactionAsync(client, owner.AccessToken,
            processingPublic, true)).StatusCode);

        // В общей выдаче комментариев — только комментарии к Public + Ready видео.
        var commentsBeforeHide = (await client.GetAsync("/api/comment"))
            .Content.ReadFromJsonAsync<JsonElement>(JsonOptions).Result
            .EnumerateArray().Select(c => c.GetProperty("text").GetString()).ToList();
        Assert.Contains("viewer on public", commentsBeforeHide);
        Assert.DoesNotContain("viewer on unlisted", commentsBeforeHide);
        Assert.DoesNotContain("viewer on private", commentsBeforeHide);
        Assert.DoesNotContain("viewer on processing", commentsBeforeHide);
        Assert.DoesNotContain("owner on private", commentsBeforeHide);
        Assert.DoesNotContain("owner on processing", commentsBeforeHide);

        // Приватность профиля автора сохраняется: скрытый профиль запрещает чужим комментарии и реакции.
        var hideProfile = await SendAuthorizedJsonAsync(client, HttpMethod.Put, "/api/users/me/privacy",
            owner.AccessToken, new { isProfilePublic = false });
        Assert.Equal(HttpStatusCode.OK, hideProfile.StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await CreateCommentAsync(client, viewer.AccessToken,
            publicReady, "viewer on hidden author")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await CreateReactionAsync(client, viewer.AccessToken,
            publicReady, true)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await CreateCommentAsync(client, owner.AccessToken,
            publicReady, "owner on own hidden profile")).StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            Assert.False(await db.Comments.AnyAsync(c => c.Text == "viewer on hidden author"));
            Assert.False(await db.Comments.AnyAsync(c => c.Text == "viewer on private"));
            Assert.False(await db.VideoReactions.AnyAsync(r => r.UserId == viewer.UserId && r.VideoId == privateReady));
            Assert.False(await db.VideoReactions.AnyAsync(r => r.UserId == viewer.UserId && r.VideoId == processingPublic));
            Assert.True(await db.VideoReactions.AnyAsync(r => r.UserId == owner.UserId && r.VideoId == privateReady));
        }
    }

    private static Task<HttpResponseMessage> CreateCommentAsync(
        HttpClient client,
        string accessToken,
        Guid videoId,
        string text)
    {
        return SendAuthorizedJsonAsync(client, HttpMethod.Post, "/api/comment", accessToken, new
        {
            videoId,
            text
        });
    }

    private static Task<HttpResponseMessage> CreateReactionAsync(
        HttpClient client,
        string accessToken,
        Guid videoId,
        bool isLike)
    {
        return SendAuthorizedJsonAsync(client, HttpMethod.Post, "/api/videoreaction", accessToken, new
        {
            videoId,
            isLike
        });
    }

    private static async Task SetVideoStateAsync(
        ApplicationDbContext db,
        Guid videoId,
        VideoStatus status,
        VideoVisibility visibility)
    {
        var video = await db.Videos.SingleAsync(v => v.Id == videoId);
        video.Status = status;
        video.Visibility = visibility;
    }

    private static async Task<JsonElement> GetVideoListAsync(HttpClient client, string? accessToken)
    {
        var response = await SendAuthorizedAsync(client, HttpMethod.Get, "/api/videos", accessToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
    }

    private static Task<HttpResponseMessage> GetVideoAsync(HttpClient client, Guid videoId, string? accessToken)
    {
        return SendAuthorizedAsync(client, HttpMethod.Get, $"/api/videos/{videoId}", accessToken);
    }

    private static async Task<Guid> CreateVideoAsync(HttpClient client, string accessToken, Guid categoryId)
    {
        var response = await SendAuthorizedJsonAsync(client, HttpMethod.Post, "/api/videos", accessToken, new
        {
            title = "Video",
            description = "desc",
            videoUrl = "https://example.com/video.mp4",
            categoryId
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        return body.GetProperty("id").GetGuid();
    }

    private static async Task<(string AccessToken, Guid UserId)> RegisterAsync(
        HttpClient client,
        string userName,
        string email)
    {
        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            userName,
            email,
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
        string url,
        string? accessToken)
    {
        var request = new HttpRequestMessage(method, url);

        if (!string.IsNullOrEmpty(accessToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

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
