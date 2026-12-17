using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Backend.Domain.Entities;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using Xunit;

namespace Backend.Tests;

public class SecurityFlowTests
{
    private const string Password = "StrongPassword123456";
    private const string NewPassword = "AnotherStrongPassword654321";
    private const string CookieName = "veyra_refresh_token";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task AccessToken_StopsWorking_AfterLogout_RevokeSessions_AndPasswordChange()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = false
        });

        var sessionA = await RegisterAsync(client, "revokeuser", "revoke@example.com");
        var sessionB = await LoginAsync(client, "revoke@example.com", Password);
        var sessionC = await LoginAsync(client, "revoke@example.com", Password);

        // Все три сессии активны.
        Assert.Equal(HttpStatusCode.OK, (await SendAuthorizedAsync(client, HttpMethod.Get,
            "/api/users/me/account", sessionA.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAuthorizedAsync(client, HttpMethod.Get,
            "/api/users/me/account", sessionB.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAuthorizedAsync(client, HttpMethod.Get,
            "/api/users/me/account", sessionC.AccessToken)).StatusCode);

        // Отзыв других сессий: текущая остаётся, чужие access-токены перестают работать сразу.
        var revokeResponse = await SendAuthorizedAsync(client, HttpMethod.Delete,
            "/api/users/me/account/sessions", sessionB.AccessToken);
        Assert.Equal(HttpStatusCode.OK, revokeResponse.StatusCode);
        var revoked = await revokeResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal(2, revoked.GetProperty("revokedCount").GetInt32());

        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAuthorizedAsync(client, HttpMethod.Get,
            "/api/users/me/account", sessionA.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAuthorizedAsync(client, HttpMethod.Get,
            "/api/auth/me", sessionA.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAuthorizedAsync(client, HttpMethod.Get,
            "/api/users/me/account", sessionC.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAuthorizedAsync(client, HttpMethod.Get,
            "/api/users/me/account", sessionB.AccessToken)).StatusCode);

        // Выход по access-токену (без refresh cookie) завершает текущую сессию.
        var logoutResponse = await SendAuthorizedAsync(client, HttpMethod.Post, "/api/auth/logout", sessionB.AccessToken);
        Assert.Equal(HttpStatusCode.OK, logoutResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAuthorizedAsync(client, HttpMethod.Get,
            "/api/users/me/account", sessionB.AccessToken)).StatusCode);

        // Смена пароля: текущая сессия продолжает работать, остальные access-токены — нет.
        var sessionD = await LoginAsync(client, "revoke@example.com", Password);
        var sessionE = await LoginAsync(client, "revoke@example.com", Password);

        var changePassword = await SendAuthorizedJsonAsync(client, HttpMethod.Put,
            "/api/users/me/account/password", sessionD.AccessToken,
            new { currentPassword = Password, newPassword = NewPassword });
        Assert.Equal(HttpStatusCode.OK, changePassword.StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await SendAuthorizedAsync(client, HttpMethod.Get,
            "/api/users/me/account", sessionD.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAuthorizedAsync(client, HttpMethod.Get,
            "/api/users/me/account", sessionE.AccessToken)).StatusCode);
    }

    [Fact]
    public async Task AccessToken_SurvivesRefreshRotation_AndDiesAfterReuseDetection()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = false
        });

        var registerResponse = await client.PostAsJsonAsync("/api/auth/register", new
        {
            userName = "refreshuser",
            email = "refresh@example.com",
            password = Password
        });
        Assert.Equal(HttpStatusCode.OK, registerResponse.StatusCode);
        var registered = await registerResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        var firstAccessToken = registered.GetProperty("accessToken").GetString()!;
        var firstRefreshCookie = ExtractCookieValue(registerResponse);

        Assert.Equal(HttpStatusCode.OK, (await SendAuthorizedAsync(client, HttpMethod.Get,
            "/api/auth/me", firstAccessToken)).StatusCode);

        // Ротация refresh-токена не должна ломать уже выданный access-токен.
        var refreshResponse = await PostWithCookieAsync(client, "/api/auth/refresh", firstRefreshCookie);
        Assert.Equal(HttpStatusCode.OK, refreshResponse.StatusCode);
        var refreshed = await refreshResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        var secondAccessToken = refreshed.GetProperty("accessToken").GetString()!;
        var secondRefreshCookie = ExtractCookieValue(refreshResponse);
        Assert.NotEqual(firstRefreshCookie, secondRefreshCookie);

        Assert.Equal(HttpStatusCode.OK, (await SendAuthorizedAsync(client, HttpMethod.Get,
            "/api/auth/me", firstAccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAuthorizedAsync(client, HttpMethod.Get,
            "/api/auth/me", secondAccessToken)).StatusCode);

        // Повторное использование старого refresh-токена отзывает все сессии пользователя.
        var reuseResponse = await PostWithCookieAsync(client, "/api/auth/refresh", firstRefreshCookie);
        Assert.Equal(HttpStatusCode.Unauthorized, reuseResponse.StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAuthorizedAsync(client, HttpMethod.Get,
            "/api/auth/me", firstAccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAuthorizedAsync(client, HttpMethod.Get,
            "/api/auth/me", secondAccessToken)).StatusCode);
    }

    [Fact]
    public async Task EmailChange_TokenIsBoundToCurrentUser()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = false
        });

        var owner = await RegisterAsync(client, "emailowner", "emailowner@example.com");
        var stranger = await RegisterAsync(client, "emailstranger", "emailstranger@example.com");

        var requestResponse = await SendAuthorizedJsonAsync(client, HttpMethod.Post, "/api/users/me/account/email",
            owner.AccessToken, new { newEmail = "emailowner-new@example.com", currentPassword = Password });
        Assert.Equal(HttpStatusCode.OK, requestResponse.StatusCode);
        var token = ExtractToken(factory.EmailSender.Sent.Last().TextBody);

        // Аноним не может подтвердить.
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync(
            "/api/users/me/account/email/confirm", new { token })).StatusCode);

        // Чужой авторизованный пользователь не может использовать токен.
        var foreignResponse = await SendAuthorizedJsonAsync(client, HttpMethod.Post,
            "/api/users/me/account/email/confirm", stranger.AccessToken, new { token });
        Assert.Equal(HttpStatusCode.BadRequest, foreignResponse.StatusCode);

        // Чужой пользователь не должен "сжечь" токен: владелец всё ещё может подтвердить.
        var ownerConfirm = await SendAuthorizedJsonAsync(client, HttpMethod.Post,
            "/api/users/me/account/email/confirm", owner.AccessToken, new { token });
        Assert.Equal(HttpStatusCode.OK, ownerConfirm.StatusCode);
        var confirmed = await ownerConfirm.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal("emailowner-new@example.com", confirmed.GetProperty("email").GetString());

        // Почта чужого пользователя не изменилась.
        var strangerAccount = await SendAuthorizedAsync(client, HttpMethod.Get,
            "/api/users/me/account", stranger.AccessToken);
        var strangerAccountJson = await strangerAccount.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal("emailstranger@example.com", strangerAccountJson.GetProperty("email").GetString());
    }

    [Fact]
    public async Task UserAvatar_PublicEndpoint_RespectsPrivacy()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = false
        });

        var owner = await RegisterAsync(client, "avatarowner", "avatarowner@example.com");
        var viewer = await RegisterAsync(client, "avatarviewer", "avatarviewer@example.com");

        // Нет аватара — 404 даже у существующего пользователя.
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/users/{owner.UserId}/avatar")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/users/{Guid.NewGuid()}/avatar")).StatusCode);

        var uploadResponse = await SendAvatarAsync(client, owner.AccessToken, "avatar.png", "image/png",
            CreatePngBytes());
        Assert.Equal(HttpStatusCode.OK, uploadResponse.StatusCode);
        var uploaded = await uploadResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        var avatarUrl = uploaded.GetProperty("avatarUrl").GetString();
        Assert.StartsWith($"/api/users/{owner.UserId}/avatar?v=", avatarUrl);

        // Публичный endpoint доступен анонимно и отдаёт изображение.
        var publicAvatar = await client.GetAsync($"/api/users/{owner.UserId}/avatar");
        Assert.Equal(HttpStatusCode.OK, publicAvatar.StatusCode);
        Assert.Equal("image/png", publicAvatar.Content.Headers.ContentType?.MediaType);
        Assert.NotEmpty(await publicAvatar.Content.ReadAsByteArrayAsync());

        // /api/users/me/avatar по-прежнему требует авторизации.
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/users/me/avatar")).StatusCode);

        // Публичный профиль отдаёт публичный avatarUrl.
        var publicProfile = await client.GetAsync($"/api/user/{owner.UserId}");
        Assert.Equal(HttpStatusCode.OK, publicProfile.StatusCode);
        var publicProfileJson = await publicProfile.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.StartsWith($"/api/users/{owner.UserId}/avatar?v=",
            publicProfileJson.GetProperty("avatarUrl").GetString());

        // Скрытый профиль: аватар недоступен анонимам и другим, но доступен владельцу.
        var hideResponse = await SendAuthorizedJsonAsync(client, HttpMethod.Put, "/api/users/me/privacy",
            owner.AccessToken, new { isProfilePublic = false });
        Assert.Equal(HttpStatusCode.OK, hideResponse.StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/users/{owner.UserId}/avatar")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedAsync(client, HttpMethod.Get,
            $"/api/users/{owner.UserId}/avatar", viewer.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAuthorizedAsync(client, HttpMethod.Get,
            $"/api/users/{owner.UserId}/avatar", owner.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAuthorizedAsync(client, HttpMethod.Get,
            "/api/users/me/avatar", owner.AccessToken)).StatusCode);
    }

    [Fact]
    public async Task Privacy_HidesVideosCommentsAndChannelOfHiddenProfile()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = false
        });

        var owner = await RegisterAsync(client, "privacyvideo", "privacyvideo@example.com");
        var viewer = await RegisterAsync(client, "privacyviewer", "privacyviewer@example.com");

        var categoryId = Guid.NewGuid();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.Categories.Add(new Category { Id = categoryId, Name = "Privacy category" });
            await db.SaveChangesAsync();
        }

        var ownerVideoId = await CreateVideoAsync(client, owner.AccessToken, categoryId);
        var viewerVideoId = await CreateVideoAsync(client, viewer.AccessToken, categoryId);

        Assert.Equal(HttpStatusCode.OK, (await CreateCommentAsync(client, viewer.AccessToken, ownerVideoId,
            "viewer on hidden video")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await CreateCommentAsync(client, owner.AccessToken, viewerVideoId,
            "hidden author on public video")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await CreateCommentAsync(client, viewer.AccessToken, viewerVideoId,
            "viewer on public video")).StatusCode);

        var channelId = await GetChannelIdAsync(client, owner.AccessToken);

        // До скрытия всё видно.
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/videos/{ownerVideoId}")).StatusCode);
        var commentsBefore = await GetCommentsAsync(client);
        Assert.Equal(3, commentsBefore.Count);

        // Скрываем профиль.
        var hideResponse = await SendAuthorizedJsonAsync(client, HttpMethod.Put, "/api/users/me/privacy",
            owner.AccessToken, new { isProfilePublic = false });
        Assert.Equal(HttpStatusCode.OK, hideResponse.StatusCode);

        // Видео скрытого автора пропадает из списка и недоступно по id всем, кроме владельца.
        var videosForViewer = await GetVideosAsync(client, viewer.AccessToken);
        Assert.DoesNotContain(videosForViewer.EnumerateArray(), v => v.GetProperty("id").GetGuid() == ownerVideoId);
        Assert.Contains(videosForViewer.EnumerateArray(), v => v.GetProperty("id").GetGuid() == viewerVideoId);

        var videosAnonymously = await GetVideosAsync(client, null);
        Assert.DoesNotContain(videosAnonymously.EnumerateArray(), v => v.GetProperty("id").GetGuid() == ownerVideoId);

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/videos/{ownerVideoId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedAsync(client, HttpMethod.Get,
            $"/api/videos/{ownerVideoId}", viewer.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAuthorizedAsync(client, HttpMethod.Get,
            $"/api/videos/{ownerVideoId}", owner.AccessToken)).StatusCode);

        // Комментарии скрытого автора и комментарии к скрытому видео не показываются.
        var commentsAfter = await GetCommentsAsync(client);
        var visibleTexts = commentsAfter.Select(c => c.GetProperty("text").GetString()).ToList();
        Assert.DoesNotContain("viewer on hidden video", visibleTexts);
        Assert.DoesNotContain("hidden author on public video", visibleTexts);
        Assert.Contains("viewer on public video", visibleTexts);

        // Канал скрытого профиля пропадает из каталога, но владелец видит его.
        var channelsForViewer = await GetChannelsAsync(client, viewer.AccessToken);
        Assert.DoesNotContain(channelsForViewer.EnumerateArray(), c => c.GetProperty("id").GetGuid() == channelId);
        var channelsForOwner = await GetChannelsAsync(client, owner.AccessToken);
        Assert.Contains(channelsForOwner.EnumerateArray(), c => c.GetProperty("id").GetGuid() == channelId);

        // Открытый профиль с запретом поиска: прямой доступ есть, в каталогах нет.
        var openButHiddenFromSearch = await SendAuthorizedJsonAsync(client, HttpMethod.Put, "/api/users/me/privacy",
            owner.AccessToken, new { isProfilePublic = true, isDiscoverable = false });
        Assert.Equal(HttpStatusCode.OK, openButHiddenFromSearch.StatusCode);

        var channelsAfterOpen = await GetChannelsAsync(client, null);
        Assert.DoesNotContain(channelsAfterOpen.EnumerateArray(), c => c.GetProperty("id").GetGuid() == channelId);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/channel/{channelId}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/videos/{ownerVideoId}")).StatusCode);
    }

    private static async Task<JsonElement> GetVideosAsync(HttpClient client, string? accessToken)
    {
        var response = await SendAuthorizedAsync(client, HttpMethod.Get, "/api/videos", accessToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
    }

    private static async Task<JsonElement> GetChannelsAsync(HttpClient client, string? accessToken)
    {
        var response = await SendAuthorizedAsync(client, HttpMethod.Get, "/api/channel", accessToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
    }

    private static async Task<List<JsonElement>> GetCommentsAsync(HttpClient client)
    {
        var response = await client.GetAsync("/api/comment");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions)).EnumerateArray().ToList();
    }

    private static async Task<Guid> GetChannelIdAsync(HttpClient client, string accessToken)
    {
        var response = await SendAuthorizedAsync(client, HttpMethod.Get, "/api/channel/me", accessToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        return body.GetProperty("id").GetGuid();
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

    private static byte[] CreatePngBytes()
    {
        using var image = new Image<Rgba32>(8, 8);
        using var stream = new MemoryStream();
        image.SaveAsPng(stream);
        return stream.ToArray();
    }

    private static Task<HttpResponseMessage> SendAvatarAsync(
        HttpClient client,
        string accessToken,
        string fileName,
        string contentType,
        byte[] content)
    {
        var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(file, "file", fileName);

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/users/me/avatar")
        {
            Content = form
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client.SendAsync(request);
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

    private static async Task<(string AccessToken, Guid UserId)> LoginAsync(
        HttpClient client,
        string email,
        string password)
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);

        return (
            body.GetProperty("accessToken").GetString()!,
            body.GetProperty("user").GetProperty("id").GetGuid());
    }

    private static string ExtractToken(string body)
    {
        const string marker = "Код подтверждения: ";
        var start = body.IndexOf(marker, StringComparison.Ordinal);
        Assert.True(start >= 0, "В письме не найден код подтверждения");
        start += marker.Length;
        var end = body.IndexOf('\n', start);
        return (end < 0 ? body[start..] : body[start..end]).Trim();
    }

    private static Task<HttpResponseMessage> PostWithCookieAsync(
        HttpClient client,
        string url,
        string cookieValue)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Add("Cookie", $"{CookieName}={cookieValue}");
        return client.SendAsync(request);
    }

    private static string ExtractCookieValue(HttpResponseMessage response)
    {
        var values = response.Headers.TryGetValues("Set-Cookie", out var setCookies)
            ? setCookies
            : Enumerable.Empty<string>();

        var header = values.FirstOrDefault(v => v.StartsWith(CookieName + "=", StringComparison.Ordinal));
        Assert.NotNull(header);
        return header!.Split(';')[0].Split('=', 2)[1];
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
