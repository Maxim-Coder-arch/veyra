using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using Xunit;

namespace Backend.Tests;

public class ProfileFlowTests
{
    private const string Password = "StrongPassword123456";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task Profile_GetUpdate_ValidatesAndDoesNotOverwriteChannel()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = false
        });

        var anonymousMe = await client.GetAsync("/api/users/me");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousMe.StatusCode);

        var first = await RegisterAsync(client, "profile1", "profile1@example.com", "Profile One");
        var second = await RegisterAsync(client, "profile2", "profile2@example.com");

        var meResponse = await SendAuthorizedAsync(client, HttpMethod.Get, "/api/users/me", first.AccessToken);
        Assert.Equal(HttpStatusCode.OK, meResponse.StatusCode);
        var me = await meResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal("profile1", me.GetProperty("username").GetString());
        Assert.Equal("Profile One", me.GetProperty("displayName").GetString());
        Assert.Equal("profile1@example.com", me.GetProperty("email").GetString());
        Assert.Equal(JsonValueKind.Null, me.GetProperty("description").ValueKind);
        Assert.Equal(JsonValueKind.Null, me.GetProperty("avatarUrl").ValueKind);
        Assert.True(me.GetProperty("createdAt").GetDateTime() > DateTime.MinValue);

        var updateResponse = await SendAuthorizedJsonAsync(client, HttpMethod.Put, "/api/users/me", first.AccessToken, new
        {
            username = "Profile1New",
            displayName = "New Name",
            description = "About me"
        });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await updateResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal("Profile1New", updated.GetProperty("username").GetString());
        Assert.Equal("New Name", updated.GetProperty("displayName").GetString());
        Assert.Equal("About me", updated.GetProperty("description").GetString());

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var channel = await db.Channels.SingleAsync(c => c.UserId == first.UserId);
            Assert.Equal("Profile One", channel.Name);
            Assert.Equal("profile1", channel.Slug);
        }

        // Настройки канала задаются отдельно и не должны сбрасываться при изменении профиля.
        var channelUpdate = await SendAuthorizedJsonAsync(client, HttpMethod.Put, "/api/channel/me",
            first.AccessToken, new
            {
                name = "Studio Name",
                slug = "studio-slug",
                description = "Channel description"
            });
        Assert.Equal(HttpStatusCode.OK, channelUpdate.StatusCode);

        var secondProfileUpdate = await SendAuthorizedJsonAsync(client, HttpMethod.Put, "/api/users/me",
            first.AccessToken, new
            {
                username = "Profile1Newer",
                displayName = "Newer Name",
                description = "About me again"
            });
        Assert.Equal(HttpStatusCode.OK, secondProfileUpdate.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var channel = await db.Channels.SingleAsync(c => c.UserId == first.UserId);
            Assert.Equal("Studio Name", channel.Name);
            Assert.Equal("studio-slug", channel.Slug);
            Assert.Equal("Channel description", channel.Description);
        }

        var duplicateResponse = await SendAuthorizedJsonAsync(client, HttpMethod.Put, "/api/users/me", first.AccessToken, new
        {
            username = "PROFILE2",
            displayName = "Duplicate",
            description = (string?)null
        });
        Assert.Equal(HttpStatusCode.BadRequest, duplicateResponse.StatusCode);

        var shortUsernameResponse = await SendAuthorizedJsonAsync(client, HttpMethod.Put, "/api/users/me", first.AccessToken, new
        {
            username = "ab",
            displayName = "Short",
            description = (string?)null
        });
        Assert.Equal(HttpStatusCode.BadRequest, shortUsernameResponse.StatusCode);

        var authMeResponse = await SendAuthorizedAsync(client, HttpMethod.Get, "/api/auth/me", first.AccessToken);
        Assert.Equal(HttpStatusCode.OK, authMeResponse.StatusCode);
        var authMe = await authMeResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal("Profile1Newer", authMe.GetProperty("username").GetString());
        Assert.Equal("Newer Name", authMe.GetProperty("displayName").GetString());

        Assert.NotEqual(Guid.Empty, second.UserId);
    }

    [Fact]
    public async Task Avatar_UploadGetReplaceDelete_AndValidation()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = false
        });

        var user = await RegisterAsync(client, "avataruser", "avatar@example.com");

        var anonymousAvatar = await client.GetAsync("/api/users/me/avatar");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousAvatar.StatusCode);

        var missingAvatar = await SendAuthorizedAsync(client, HttpMethod.Get, "/api/users/me/avatar", user.AccessToken);
        Assert.Equal(HttpStatusCode.NotFound, missingAvatar.StatusCode);

        var invalidResponse = await SendAvatarAsync(client, user.AccessToken, "notes.txt", "text/plain",
            "not an image"u8.ToArray());
        Assert.Equal(HttpStatusCode.BadRequest, invalidResponse.StatusCode);

        var tooLarge = new byte[3 * 1024 * 1024 + 1];
        tooLarge[0] = 0x89;
        tooLarge[1] = 0x50;
        tooLarge[2] = 0x4E;
        tooLarge[3] = 0x47;
        tooLarge[4] = 0x0D;
        tooLarge[5] = 0x0A;
        tooLarge[6] = 0x1A;
        tooLarge[7] = 0x0A;

        var tooLargeResponse = await SendAvatarAsync(client, user.AccessToken, "big.png", "image/png", tooLarge);
        Assert.Equal(HttpStatusCode.BadRequest, tooLargeResponse.StatusCode);

        var png = CreateImageBytes("png");
        var uploadResponse = await SendAvatarAsync(client, user.AccessToken, "avatar.png", "image/png", png);
        Assert.Equal(HttpStatusCode.OK, uploadResponse.StatusCode);
        var uploaded = await uploadResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        var avatarUrl = uploaded.GetProperty("avatarUrl").GetString();
        Assert.NotNull(avatarUrl);
        Assert.StartsWith($"/api/users/{user.UserId}/avatar?v=", avatarUrl);

        var avatarResponse = await SendAuthorizedAsync(client, HttpMethod.Get, "/api/users/me/avatar", user.AccessToken);
        Assert.Equal(HttpStatusCode.OK, avatarResponse.StatusCode);
        Assert.Equal("image/png", avatarResponse.Content.Headers.ContentType?.MediaType);
        Assert.NotEmpty(await avatarResponse.Content.ReadAsByteArrayAsync());

        var jpeg = CreateImageBytes("jpeg");
        var replaceResponse = await SendAvatarAsync(client, user.AccessToken, "avatar.jpg", "image/jpeg", jpeg);
        Assert.Equal(HttpStatusCode.OK, replaceResponse.StatusCode);

        var replacedAvatar = await SendAuthorizedAsync(client, HttpMethod.Get, "/api/users/me/avatar", user.AccessToken);
        Assert.Equal(HttpStatusCode.OK, replacedAvatar.StatusCode);
        Assert.Equal("image/jpeg", replacedAvatar.Content.Headers.ContentType?.MediaType);
        Assert.NotEmpty(await replacedAvatar.Content.ReadAsByteArrayAsync());

        var webp = CreateImageBytes("webp");
        var webpResponse = await SendAvatarAsync(client, user.AccessToken, "avatar.webp", "image/webp", webp);
        Assert.Equal(HttpStatusCode.OK, webpResponse.StatusCode);

        var webpAvatar = await SendAuthorizedAsync(client, HttpMethod.Get, "/api/users/me/avatar", user.AccessToken);
        Assert.Equal(HttpStatusCode.OK, webpAvatar.StatusCode);
        Assert.Equal("image/webp", webpAvatar.Content.Headers.ContentType?.MediaType);
        Assert.NotEmpty(await webpAvatar.Content.ReadAsByteArrayAsync());

        var deleteResponse = await SendAuthorizedAsync(client, HttpMethod.Delete, "/api/users/me/avatar", user.AccessToken);
        Assert.Equal(HttpStatusCode.OK, deleteResponse.StatusCode);
        var deleted = await deleteResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal(JsonValueKind.Null, deleted.GetProperty("avatarUrl").ValueKind);

        var avatarAfterDelete = await SendAuthorizedAsync(client, HttpMethod.Get, "/api/users/me/avatar", user.AccessToken);
        Assert.Equal(HttpStatusCode.NotFound, avatarAfterDelete.StatusCode);

        var meAfterDelete = await SendAuthorizedAsync(client, HttpMethod.Get, "/api/users/me", user.AccessToken);
        var me = await meAfterDelete.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal(JsonValueKind.Null, me.GetProperty("avatarUrl").ValueKind);

        var deleteAgain = await SendAuthorizedAsync(client, HttpMethod.Delete, "/api/users/me/avatar", user.AccessToken);
        Assert.Equal(HttpStatusCode.OK, deleteAgain.StatusCode);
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
}
