using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Backend.Domain.Entities;
using Backend.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Backend.Tests;

public class AuthFlowTests
{
    private const string Password = "StrongPassword123456";
    private const string CookieName = "veyra_refresh_token";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task Register_Login_Me_Refresh_ReuseDetection_Logout()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = false
        });

        var registerResponse = await client.PostAsJsonAsync("/api/auth/register", new
        {
            userName = "tester",
            email = "Tester@Example.com",
            password = Password,
            displayName = "Tester"
        });

        Assert.Equal(HttpStatusCode.OK, registerResponse.StatusCode);
        var registered = await registerResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        var accessToken = registered.GetProperty("accessToken").GetString();
        Assert.False(string.IsNullOrWhiteSpace(accessToken));
        Assert.Equal("tester@example.com", registered.GetProperty("user").GetProperty("email").GetString());

        var registerCookie = ExtractCookie(registerResponse);
        Assert.NotNull(registerCookie);
        Assert.Contains("httponly", registerCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("path=/api/auth", registerCookie, StringComparison.OrdinalIgnoreCase);

        var meAnonymous = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, meAnonymous.StatusCode);

        var meAuthorized = await SendAuthorizedGetAsync(client, "/api/auth/me", accessToken!);
        Assert.Equal(HttpStatusCode.OK, meAuthorized.StatusCode);

        var loginWrong = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "tester@example.com",
            password = "WrongPassword123456"
        });
        Assert.Equal(HttpStatusCode.Unauthorized, loginWrong.StatusCode);

        var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "TESTER@example.com",
            password = Password
        });
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var firstCookie = ExtractCookieValue(loginResponse);
        Assert.False(string.IsNullOrWhiteSpace(firstCookie));

        var refreshResponse = await PostWithCookieAsync(client, "/api/auth/refresh", firstCookie);
        Assert.Equal(HttpStatusCode.OK, refreshResponse.StatusCode);
        var refreshed = await refreshResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.False(string.IsNullOrWhiteSpace(refreshed.GetProperty("accessToken").GetString()));
        var secondCookie = ExtractCookieValue(refreshResponse);
        Assert.False(string.IsNullOrWhiteSpace(secondCookie));
        Assert.NotEqual(firstCookie, secondCookie);

        var reuseResponse = await PostWithCookieAsync(client, "/api/auth/refresh", firstCookie);
        Assert.Equal(HttpStatusCode.Unauthorized, reuseResponse.StatusCode);

        var afterReuseResponse = await PostWithCookieAsync(client, "/api/auth/refresh", secondCookie);
        Assert.Equal(HttpStatusCode.Unauthorized, afterReuseResponse.StatusCode);

        var reloginResponse = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "tester@example.com",
            password = Password
        });
        Assert.Equal(HttpStatusCode.OK, reloginResponse.StatusCode);
        var thirdCookie = ExtractCookieValue(reloginResponse);

        var logoutResponse = await PostWithCookieAsync(client, "/api/auth/logout", thirdCookie);
        Assert.Equal(HttpStatusCode.OK, logoutResponse.StatusCode);

        var refreshAfterLogout = await PostWithCookieAsync(client, "/api/auth/refresh", thirdCookie);
        Assert.Equal(HttpStatusCode.Unauthorized, refreshAfterLogout.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoints_UseAuthorIdFromJwt()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = false
        });

        var registerResponse = await client.PostAsJsonAsync("/api/auth/register", new
        {
            userName = "author",
            email = "author@example.com",
            password = Password
        });

        Assert.Equal(HttpStatusCode.OK, registerResponse.StatusCode);
        var registered = await registerResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        var accessToken = registered.GetProperty("accessToken").GetString()!;
        var userId = registered.GetProperty("user").GetProperty("id").GetGuid();

        var categoryId = Guid.NewGuid();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.Categories.Add(new Category { Id = categoryId, Name = "Test category" });
            await db.SaveChangesAsync();
        }

        var anonymousVideo = await client.PostAsJsonAsync("/api/video", new
        {
            title = "Anon video",
            description = "desc",
            videoUrl = "https://example.com/video.mp4",
            categoryId
        });
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousVideo.StatusCode);

        using var videoRequest = new HttpRequestMessage(HttpMethod.Post, "/api/video")
        {
            Content = JsonContent.Create(new
            {
                title = "Video",
                description = "desc",
                videoUrl = "https://example.com/video.mp4",
                categoryId
            })
        };
        videoRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var videoResponse = await client.SendAsync(videoRequest);
        Assert.Equal(HttpStatusCode.Created, videoResponse.StatusCode);
        var video = await videoResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal(userId, video.GetProperty("authorId").GetGuid());

        var anonymousComment = await client.PostAsJsonAsync("/api/comment", new
        {
            videoId = video.GetProperty("id").GetGuid(),
            text = "Anon"
        });
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousComment.StatusCode);

        using var commentRequest = new HttpRequestMessage(HttpMethod.Post, "/api/comment")
        {
            Content = JsonContent.Create(new
            {
                videoId = video.GetProperty("id").GetGuid(),
                text = "Comment"
            })
        };
        commentRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var commentResponse = await client.SendAsync(commentRequest);
        Assert.Equal(HttpStatusCode.OK, commentResponse.StatusCode);
        var comment = await commentResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal(userId, comment.GetProperty("authorId").GetGuid());
    }

    [Fact]
    public async Task Register_ValidationAndDuplicateChecks()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = false
        });

        var shortPassword = await client.PostAsJsonAsync("/api/auth/register", new
        {
            userName = "shorty",
            email = "shorty@example.com",
            password = "short1"
        });
        Assert.Equal(HttpStatusCode.BadRequest, shortPassword.StatusCode);

        var first = await client.PostAsJsonAsync("/api/auth/register", new
        {
            userName = "unique",
            email = "unique@example.com",
            password = Password
        });
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        var duplicateEmail = await client.PostAsJsonAsync("/api/auth/register", new
        {
            userName = "another",
            email = "UNIQUE@example.com",
            password = Password
        });
        Assert.Equal(HttpStatusCode.BadRequest, duplicateEmail.StatusCode);

        var duplicateUsername = await client.PostAsJsonAsync("/api/auth/register", new
        {
            userName = "Unique",
            email = "another@example.com",
            password = Password
        });
        Assert.Equal(HttpStatusCode.BadRequest, duplicateUsername.StatusCode);

        var unknownLogin = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "nobody@example.com",
            password = Password
        });
        Assert.Equal(HttpStatusCode.Unauthorized, unknownLogin.StatusCode);
    }

    private static async Task<HttpResponseMessage> SendAuthorizedGetAsync(
        HttpClient client,
        string url,
        string accessToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return await client.SendAsync(request);
    }

    private static async Task<HttpResponseMessage> PostWithCookieAsync(
        HttpClient client,
        string url,
        string cookieValue)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Add("Cookie", $"{CookieName}={cookieValue}");
        return await client.SendAsync(request);
    }

    private static string? ExtractCookie(HttpResponseMessage response)
    {
        return response.Headers.TryGetValues("Set-Cookie", out var values)
            ? values.FirstOrDefault(v => v.StartsWith(CookieName + "=", StringComparison.Ordinal))
            : null;
    }

    private static string ExtractCookieValue(HttpResponseMessage response)
    {
        var header = ExtractCookie(response);
        Assert.NotNull(header);
        var value = header!.Split(';')[0].Split('=', 2)[1];
        return value;
    }
}
