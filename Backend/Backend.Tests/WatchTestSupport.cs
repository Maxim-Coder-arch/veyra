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

/// <summary>Общие помощники для тестов watch-страницы, комментариев, реакций, подписок и related.</summary>
internal static class WatchTestSupport
{
    public const string Password = "StrongPassword123456";

    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static HttpClient CreateClient(WebApplicationFactory<Program> factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

    public static async Task<(string AccessToken, Guid UserId)> RegisterAsync(
        HttpClient client,
        string userName,
        string? email = null)
    {
        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            userName,
            email = email ?? $"{userName}@example.com",
            password = Password
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);

        return (
            body.GetProperty("accessToken").GetString()!,
            body.GetProperty("user").GetProperty("id").GetGuid());
    }

    public static Task<HttpResponseMessage> SendAuthorizedAsync(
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

    public static Task<HttpResponseMessage> SendAuthorizedJsonAsync(
        HttpClient client,
        HttpMethod method,
        string url,
        string? accessToken,
        object payload)
    {
        var request = new HttpRequestMessage(method, url)
        {
            Content = JsonContent.Create(payload)
        };
        if (!string.IsNullOrEmpty(accessToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        return client.SendAsync(request);
    }

    public static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.False(string.IsNullOrWhiteSpace(text), $"Пустой ответ {(int)response.StatusCode}");
        return JsonSerializer.Deserialize<JsonElement>(text, JsonOptions);
    }

    public static async Task<JsonElement> GetJsonAsync(HttpClient client, string url, string? accessToken)
    {
        var response = await SendAuthorizedAsync(client, HttpMethod.Get, url, accessToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await ReadJsonAsync(response);
    }

    public static async Task<Guid> CreateCategoryAsync(WebApplicationFactory<Program> factory, string name)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var category = new Category { Id = Guid.NewGuid(), Name = name };
        db.Categories.Add(category);
        await db.SaveChangesAsync();
        return category.Id;
    }

    public static async Task SetVideoStateAsync(
        WebApplicationFactory<Program> factory,
        Guid videoId,
        VideoStatus status,
        VideoVisibility visibility)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var video = await db.Videos.SingleAsync(v => v.Id == videoId);
        video.Status = status;
        video.Visibility = visibility;
        await db.SaveChangesAsync();
    }

    public static async Task<Guid> GetChannelIdAsync(HttpClient client, string accessToken)
    {
        var channel = await GetJsonAsync(client, "/api/channel/me", accessToken);
        return channel.GetProperty("id").GetGuid();
    }

    public static async Task<Guid> CreateCommentAsync(
        HttpClient client,
        string accessToken,
        Guid videoId,
        string text)
    {
        var response = await SendAuthorizedJsonAsync(
            client,
            HttpMethod.Post,
            $"/api/videos/{videoId}/comments",
            accessToken,
            new { text });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await ReadJsonAsync(response)).GetProperty("id").GetGuid();
    }

    public static async Task<Guid> CreateReplyAsync(
        HttpClient client,
        string accessToken,
        Guid commentId,
        string text)
    {
        var response = await SendAuthorizedJsonAsync(
            client,
            HttpMethod.Post,
            $"/api/comments/{commentId}/replies",
            accessToken,
            new { text });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await ReadJsonAsync(response)).GetProperty("id").GetGuid();
    }

    public static async Task<Guid> AddCommentAsync(
        WebApplicationFactory<Program> factory,
        Guid authorId,
        Guid videoId,
        string text,
        Guid? parentCommentId = null,
        int depth = 0,
        DateTime? createdAt = null,
        bool isDeleted = false)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var comment = new Comment
        {
            Id = Guid.NewGuid(),
            AuthorId = authorId,
            VideoId = videoId,
            ParentCommentId = parentCommentId,
            Depth = depth,
            Text = isDeleted ? string.Empty : text,
            IsDeleted = isDeleted,
            CreatedAt = createdAt ?? DateTime.UtcNow
        };
        db.Comments.Add(comment);
        await db.SaveChangesAsync();
        return comment.Id;
    }

    public static async Task AddCommentReactionAsync(
        WebApplicationFactory<Program> factory,
        Guid commentId,
        Guid userId,
        bool isLike)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.CommentReactions.Add(new CommentReaction
        {
            Id = Guid.NewGuid(),
            CommentId = commentId,
            UserId = userId,
            IsLike = isLike,
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
    }

    public static async Task AddVideoReactionAsync(
        WebApplicationFactory<Program> factory,
        Guid videoId,
        Guid userId,
        bool isLike)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.VideoReactions.Add(new VideoReaction
        {
            Id = Guid.NewGuid(),
            VideoId = videoId,
            UserId = userId,
            IsLike = isLike,
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
    }
}
