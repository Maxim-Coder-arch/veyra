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

public class VideoModelFlowTests
{
    private const string Password = "StrongPassword123456";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task Video_IsLinkedToAuthorChannel_AndReactionsAreStoredInDatabase()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = false
        });

        var owner = await RegisterAsync(client, "modelowner", "modelowner@example.com");
        var viewer = await RegisterAsync(client, "modelviewer", "modelviewer@example.com");

        var categoryId = Guid.NewGuid();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.Categories.Add(new Category { Id = categoryId, Name = "Model category" });
            await db.SaveChangesAsync();
        }

        var videoResponse = await SendAuthorizedJsonAsync(client, HttpMethod.Post, "/api/videos", owner.AccessToken, new
        {
            title = "Model video",
            description = "desc",
            videoUrl = "https://example.com/video.mp4",
            categoryId
        });
        Assert.Equal(HttpStatusCode.Created, videoResponse.StatusCode);
        var video = await videoResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        var videoId = video.GetProperty("id").GetGuid();

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var stored = await db.Videos.SingleAsync(v => v.Id == videoId);
            var channel = await db.Channels.SingleAsync(c => c.UserId == owner.UserId);

            Assert.Equal(channel.Id, stored.ChannelId);
            Assert.Equal(owner.UserId, stored.AuthorId);
            Assert.Equal(VideoContentType.Video, stored.ContentType);
            Assert.Equal(VideoStatus.Ready, stored.Status);
            Assert.Equal(VideoVisibility.Public, stored.Visibility);
        }

        // Нельзя оставить реакцию на несуществующее видео.
        var unknownVideo = await SendAuthorizedJsonAsync(client, HttpMethod.Post, "/api/videoreaction",
            viewer.AccessToken, new { videoId = Guid.NewGuid(), isLike = true });
        Assert.Equal(HttpStatusCode.NotFound, unknownVideo.StatusCode);

        var created = await SendAuthorizedJsonAsync(client, HttpMethod.Post, "/api/videoreaction",
            viewer.AccessToken, new { videoId, isLike = true });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var reaction = await created.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        var reactionId = reaction.GetProperty("id").GetGuid();

        // Повторный запрос обновляет существующую реакцию, а не создаёт дубль.
        var updated = await SendAuthorizedJsonAsync(client, HttpMethod.Post, "/api/videoreaction",
            viewer.AccessToken, new { videoId, isLike = false });
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var updatedReaction = await updated.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal(reactionId, updatedReaction.GetProperty("id").GetGuid());
        Assert.False(updatedReaction.GetProperty("isLike").GetBoolean());

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var reactions = await db.VideoReactions.Where(r => r.VideoId == videoId).ToListAsync();
            Assert.Single(reactions);
            Assert.Equal(viewer.UserId, reactions[0].UserId);
            Assert.False(reactions[0].IsLike);
        }

        // Чужую реакцию нельзя изменить или удалить.
        var foreignUpdate = await SendAuthorizedJsonAsync(client, HttpMethod.Put,
            $"/api/videoreaction/{reactionId}", owner.AccessToken, new { isLike = true });
        Assert.Equal(HttpStatusCode.NotFound, foreignUpdate.StatusCode);

        var foreignDelete = await SendAuthorizedAsync(client, HttpMethod.Delete,
            $"/api/videoreaction/{reactionId}", owner.AccessToken);
        Assert.Equal(HttpStatusCode.NotFound, foreignDelete.StatusCode);

        var deleteResponse = await SendAuthorizedAsync(client, HttpMethod.Delete,
            $"/api/videoreaction/{reactionId}", viewer.AccessToken);
        Assert.Equal(HttpStatusCode.OK, deleteResponse.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            Assert.False(await db.VideoReactions.AnyAsync(r => r.VideoId == videoId));
        }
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
