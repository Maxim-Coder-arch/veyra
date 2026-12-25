using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Backend.Domain.Entities;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Backend.Tests;

public partial class SettingsFlowTests
{
    private const string Password = "StrongPassword123456";
    private const string NewPassword = "AnotherStrongPassword654321";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task Account_Info_PasswordChange_AndSessions()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = false
        });

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/users/me/account")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/users/me/account/sessions")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.DeleteAsync("/api/users/me/account/sessions")).StatusCode);

        var first = await RegisterAsync(client, "accountuser", "account@example.com");
        var other = await RegisterAsync(client, "accountother", "accountother@example.com");

        // Информация об аккаунте: только безопасные поля.
        var accountResponse = await SendAuthorizedAsync(client, HttpMethod.Get, "/api/users/me/account", first.AccessToken);
        Assert.Equal(HttpStatusCode.OK, accountResponse.StatusCode);
        var accountJson = await accountResponse.Content.ReadAsStringAsync();
        Assert.DoesNotContain("password", accountJson, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("hash", accountJson, StringComparison.OrdinalIgnoreCase);
        var account = JsonSerializer.Deserialize<JsonElement>(accountJson, JsonOptions);
        Assert.Equal("account@example.com", account.GetProperty("email").GetString());
        Assert.False(account.GetProperty("isEmailVerified").GetBoolean());
        Assert.True(account.GetProperty("createdAt").GetDateTime() > DateTime.MinValue);
        Assert.Equal(JsonValueKind.Null, account.GetProperty("pendingEmail").ValueKind);

        // Вторая сессия с User-Agent.
        var loginResponse = await LoginAsync(client, "account@example.com", Password, "TestDevice/1.0");
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var loginBody = await loginResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        var secondAccessToken = loginBody.GetProperty("accessToken").GetString()!;
        var secondSessionId = Guid.Parse(ReadClaim(secondAccessToken, "sid")!);
        var firstSessionId = Guid.Parse(ReadClaim(first.AccessToken, "sid")!);
        Assert.NotEqual(firstSessionId, secondSessionId);

        // Список сессий: только свои, с признаком текущей.
        var sessionsResponse = await SendAuthorizedAsync(client, HttpMethod.Get,
            "/api/users/me/account/sessions", secondAccessToken);
        Assert.Equal(HttpStatusCode.OK, sessionsResponse.StatusCode);
        var sessions = (await sessionsResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions))
            .EnumerateArray().ToList();
        Assert.Contains(sessions, s => s.GetProperty("id").GetGuid() == secondSessionId && s.GetProperty("isCurrent").GetBoolean());
        Assert.Contains(sessions, s => s.GetProperty("id").GetGuid() == firstSessionId && !s.GetProperty("isCurrent").GetBoolean());
        var currentSession = sessions.Single(s => s.GetProperty("id").GetGuid() == secondSessionId);
        Assert.Equal("TestDevice/1.0", currentSession.GetProperty("userAgent").GetString());

        // Завершение всех остальных сессий.
        var revokeResponse = await SendAuthorizedAsync(client, HttpMethod.Delete,
            "/api/users/me/account/sessions", secondAccessToken);
        Assert.Equal(HttpStatusCode.OK, revokeResponse.StatusCode);
        var revoked = await revokeResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal(1, revoked.GetProperty("revokedCount").GetInt32());

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var firstToken = await db.RefreshTokens.SingleAsync(t => t.Id == firstSessionId);
            Assert.NotNull(firstToken.RevokedAt);
            var currentToken = await db.RefreshTokens.SingleAsync(t => t.Id == secondSessionId);
            Assert.Null(currentToken.RevokedAt);

            // Сессии другого пользователя не затронуты.
            var otherTokens = await db.RefreshTokens.Where(t => t.UserId == other.UserId).ToListAsync();
            Assert.NotEmpty(otherTokens);
            Assert.All(otherTokens, t => Assert.Null(t.RevokedAt));
        }

        var sessionsAfter = await SendAuthorizedAsync(client, HttpMethod.Get,
            "/api/users/me/account/sessions", secondAccessToken);
        var remaining = (await sessionsAfter.Content.ReadFromJsonAsync<JsonElement>(JsonOptions))
            .EnumerateArray().ToList();
        Assert.Single(remaining);
        Assert.Equal(secondSessionId, remaining[0].GetProperty("id").GetGuid());

        // Смена пароля: неверный текущий, слабый новый, совпадающий с текущим.
        var wrongCurrent = await SendAuthorizedJsonAsync(client, HttpMethod.Put, "/api/users/me/account/password",
            secondAccessToken, new { currentPassword = "WrongPassword123456", newPassword = NewPassword });
        Assert.Equal(HttpStatusCode.BadRequest, wrongCurrent.StatusCode);

        var weakNew = await SendAuthorizedJsonAsync(client, HttpMethod.Put, "/api/users/me/account/password",
            secondAccessToken, new { currentPassword = Password, newPassword = "short1" });
        Assert.Equal(HttpStatusCode.BadRequest, weakNew.StatusCode);

        var sameNew = await SendAuthorizedJsonAsync(client, HttpMethod.Put, "/api/users/me/account/password",
            secondAccessToken, new { currentPassword = Password, newPassword = Password });
        Assert.Equal(HttpStatusCode.BadRequest, sameNew.StatusCode);

        // Ещё одна сессия, чтобы проверить отзыв при смене пароля.
        var thirdLogin = await LoginAsync(client, "account@example.com", Password, "TestDevice/2.0");
        Assert.Equal(HttpStatusCode.OK, thirdLogin.StatusCode);
        var thirdBody = await thirdLogin.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        var thirdSessionId = Guid.Parse(ReadClaim(thirdBody.GetProperty("accessToken").GetString()!, "sid")!);

        var changeResponse = await SendAuthorizedJsonAsync(client, HttpMethod.Put, "/api/users/me/account/password",
            secondAccessToken, new { currentPassword = Password, newPassword = NewPassword });
        Assert.Equal(HttpStatusCode.OK, changeResponse.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var thirdToken = await db.RefreshTokens.SingleAsync(t => t.Id == thirdSessionId);
            Assert.NotNull(thirdToken.RevokedAt);
            var currentToken = await db.RefreshTokens.SingleAsync(t => t.Id == secondSessionId);
            Assert.Null(currentToken.RevokedAt);
        }

        var oldPasswordLogin = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "account@example.com",
            password = Password
        });
        Assert.Equal(HttpStatusCode.Unauthorized, oldPasswordLogin.StatusCode);

        var newPasswordLogin = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "account@example.com",
            password = NewPassword
        });
        Assert.Equal(HttpStatusCode.OK, newPasswordLogin.StatusCode);
    }

    [Fact]
    public async Task Account_EmailChange_RequiresConfirmation_AndTokenIsSingleUse()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = false
        });

        var user = await RegisterAsync(client, "emailuser", "old@example.com");
        var other = await RegisterAsync(client, "emailother", "taken@example.com");

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/users/me/account/email", new
        {
            newEmail = "new@example.com",
            currentPassword = Password
        })).StatusCode);

        // Неверный пароль.
        var wrongPassword = await SendAuthorizedJsonAsync(client, HttpMethod.Post, "/api/users/me/account/email",
            user.AccessToken, new { newEmail = "new@example.com", currentPassword = "WrongPassword123456" });
        Assert.Equal(HttpStatusCode.BadRequest, wrongPassword.StatusCode);

        // Занятый email.
        var taken = await SendAuthorizedJsonAsync(client, HttpMethod.Post, "/api/users/me/account/email",
            user.AccessToken, new { newEmail = "taken@example.com", currentPassword = Password });
        Assert.Equal(HttpStatusCode.Conflict, taken.StatusCode);

        // Текущий email.
        var same = await SendAuthorizedJsonAsync(client, HttpMethod.Post, "/api/users/me/account/email",
            user.AccessToken, new { newEmail = "OLD@example.com", currentPassword = Password });
        Assert.Equal(HttpStatusCode.BadRequest, same.StatusCode);

        // Отправка писем не настроена: запрос не сохраняется и возвращается 503.
        factory.EmailSender.ShouldSucceed = false;
        var unavailable = await SendAuthorizedJsonAsync(client, HttpMethod.Post, "/api/users/me/account/email",
            user.AccessToken, new { newEmail = "unavailable@example.com", currentPassword = Password });
        Assert.Equal(HttpStatusCode.ServiceUnavailable, unavailable.StatusCode);
        factory.EmailSender.ShouldSucceed = true;

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            Assert.False(await db.EmailChangeRequests.AnyAsync(r => r.NewEmail == "unavailable@example.com"));
        }

        // Успешный запрос: письмо отправлено, токен не возвращается в ответе.
        var requestResponse = await SendAuthorizedJsonAsync(client, HttpMethod.Post, "/api/users/me/account/email",
            user.AccessToken, new { newEmail = "New@Example.com", currentPassword = Password });
        Assert.Equal(HttpStatusCode.OK, requestResponse.StatusCode);
        var requestBody = await requestResponse.Content.ReadAsStringAsync();
        Assert.DoesNotContain("token", requestBody, StringComparison.OrdinalIgnoreCase);

        var emailMessage = factory.EmailSender.Sent.Last();
        Assert.Equal("new@example.com", emailMessage.To);
        var token = ExtractToken(emailMessage.TextBody);

        // До подтверждения email не меняется.
        var accountBefore = await SendAuthorizedAsync(client, HttpMethod.Get, "/api/users/me/account", user.AccessToken);
        var accountBeforeJson = await accountBefore.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal("old@example.com", accountBeforeJson.GetProperty("email").GetString());
        Assert.False(accountBeforeJson.GetProperty("isEmailVerified").GetBoolean());
        Assert.Equal("new@example.com", accountBeforeJson.GetProperty("pendingEmail").GetString());

        // Подтверждение (только для авторизованного пользователя).
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync(
            "/api/users/me/account/email/confirm", new { token })).StatusCode);

        var confirmResponse = await SendAuthorizedJsonAsync(client, HttpMethod.Post,
            "/api/users/me/account/email/confirm", user.AccessToken, new { token });
        Assert.Equal(HttpStatusCode.OK, confirmResponse.StatusCode);
        var confirmed = await confirmResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal("new@example.com", confirmed.GetProperty("email").GetString());
        Assert.True(confirmed.GetProperty("isEmailVerified").GetBoolean());
        Assert.Equal(JsonValueKind.Null, confirmed.GetProperty("pendingEmail").ValueKind);

        // Повторное использование токена запрещено.
        var reuseResponse = await SendAuthorizedJsonAsync(client, HttpMethod.Post,
            "/api/users/me/account/email/confirm", user.AccessToken, new { token });
        Assert.Equal(HttpStatusCode.BadRequest, reuseResponse.StatusCode);

        // Неизвестный токен.
        var unknownResponse = await SendAuthorizedJsonAsync(client, HttpMethod.Post,
            "/api/users/me/account/email/confirm", user.AccessToken, new { token = "unknown-token" });
        Assert.Equal(HttpStatusCode.BadRequest, unknownResponse.StatusCode);

        // Истёкший токен.
        var expiredRequest = await SendAuthorizedJsonAsync(client, HttpMethod.Post, "/api/users/me/account/email",
            user.AccessToken, new { newEmail = "expired@example.com", currentPassword = Password });
        Assert.Equal(HttpStatusCode.OK, expiredRequest.StatusCode);
        var expiredToken = ExtractToken(factory.EmailSender.Sent.Last().TextBody);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var changeRequest = await db.EmailChangeRequests.SingleAsync(r => r.NewEmail == "expired@example.com");
            changeRequest.ExpiresAt = DateTime.UtcNow.AddMinutes(-1);
            await db.SaveChangesAsync();
        }

        var expiredResponse = await SendAuthorizedJsonAsync(client, HttpMethod.Post,
            "/api/users/me/account/email/confirm", user.AccessToken, new { token = expiredToken });
        Assert.Equal(HttpStatusCode.BadRequest, expiredResponse.StatusCode);

        // Логин по новому email работает, по старому — нет.
        var oldLogin = await client.PostAsJsonAsync("/api/auth/login", new { email = "old@example.com", password = Password });
        Assert.Equal(HttpStatusCode.Unauthorized, oldLogin.StatusCode);
        var newLogin = await client.PostAsJsonAsync("/api/auth/login", new { email = "new@example.com", password = Password });
        Assert.Equal(HttpStatusCode.OK, newLogin.StatusCode);

        Assert.NotEqual(Guid.Empty, other.UserId);
    }

    [Fact]
    public async Task Account_Delete_ValidatesIdentity_AndRemovesOnlyOwnData()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = false
        });

        var owner = await RegisterAsync(client, "deleteowner", "deleteowner@example.com");
        var other = await RegisterAsync(client, "deleteother", "deleteother@example.com");

        var categoryId = Guid.NewGuid();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.Categories.Add(new Category { Id = categoryId, Name = "Delete test category" });
            await db.SaveChangesAsync();
        }

        var ownerVideo = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId);
        var otherVideo = await TestVideoSeeder.SeedVideoAsync(factory, other.UserId, categoryId);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.Comments.AddRange(
                new Comment { AuthorId = owner.UserId, VideoId = ownerVideo, Text = "owner on own" },
                new Comment { AuthorId = other.UserId, VideoId = ownerVideo, Text = "other on owner" },
                new Comment { AuthorId = owner.UserId, VideoId = otherVideo, Text = "owner on other" },
                new Comment { AuthorId = other.UserId, VideoId = otherVideo, Text = "other on other" });
            await db.SaveChangesAsync();
        }

        // Неверный пароль.
        var wrongPassword = await SendAuthorizedJsonAsync(client, HttpMethod.Delete, "/api/users/me/account",
            owner.AccessToken, new { password = "WrongPassword123456", confirmation = "DELETE" });
        Assert.Equal(HttpStatusCode.BadRequest, wrongPassword.StatusCode);

        // Неверное подтверждение.
        var wrongConfirmation = await SendAuthorizedJsonAsync(client, HttpMethod.Delete, "/api/users/me/account",
            owner.AccessToken, new { password = Password, confirmation = "yes" });
        Assert.Equal(HttpStatusCode.BadRequest, wrongConfirmation.StatusCode);

        // Успешное удаление.
        var deleteResponse = await SendAuthorizedJsonAsync(client, HttpMethod.Delete, "/api/users/me/account",
            owner.AccessToken, new { password = Password, confirmation = "DELETE" });
        Assert.Equal(HttpStatusCode.OK, deleteResponse.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            Assert.False(await db.User.AnyAsync(u => u.Id == owner.UserId));
            Assert.False(await db.Channels.AnyAsync(c => c.UserId == owner.UserId));
            Assert.False(await db.Videos.AnyAsync(v => v.AuthorId == owner.UserId));
            Assert.False(await db.Videos.AnyAsync(v => v.Id == ownerVideo));
            Assert.False(await db.Comments.AnyAsync(c => c.AuthorId == owner.UserId));
            Assert.False(await db.Comments.AnyAsync(c => c.VideoId == ownerVideo));
            Assert.False(await db.RefreshTokens.AnyAsync(t => t.UserId == owner.UserId));
            Assert.False(await db.UserPrivacySettings.AnyAsync(s => s.UserId == owner.UserId));
            Assert.False(await db.UserNotificationSettings.AnyAsync(s => s.UserId == owner.UserId));
            Assert.False(await db.UserPreferences.AnyAsync(p => p.UserId == owner.UserId));

            // Данные другого пользователя не пострадали.
            Assert.True(await db.User.AnyAsync(u => u.Id == other.UserId));
            Assert.True(await db.Videos.AnyAsync(v => v.Id == otherVideo));
            Assert.True(await db.Comments.AnyAsync(c => c.AuthorId == other.UserId && c.VideoId == otherVideo));
            Assert.True(await db.RefreshTokens.AnyAsync(t => t.UserId == other.UserId && t.RevokedAt == null));
        }

        // Удалённый пользователь не может войти.
        var login = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "deleteowner@example.com",
            password = Password
        });
        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);

        // Другой пользователь продолжает работать.
        var otherAccount = await SendAuthorizedAsync(client, HttpMethod.Get, "/api/users/me/account", other.AccessToken);
        Assert.Equal(HttpStatusCode.OK, otherAccount.StatusCode);
    }

    [Fact]
    public async Task Privacy_DefaultsUpdate_AndPublicAccessRules()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = false
        });

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/users/me/privacy")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PutAsJsonAsync("/api/users/me/privacy", new
        {
            isProfilePublic = false
        })).StatusCode);

        var owner = await RegisterAsync(client, "privacyowner", "privacyowner@example.com");
        var viewer = await RegisterAsync(client, "privacyviewer", "privacyviewer@example.com");

        // Настройки созданы при регистрации и имеют значения по умолчанию.
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var stored = await db.UserPrivacySettings.SingleAsync(s => s.UserId == owner.UserId);
            Assert.True(stored.IsProfilePublic);
            Assert.True(stored.IsSubscriptionsPublic);
            Assert.False(stored.IsLikedVideosPublic);
            Assert.False(stored.IsWatchHistoryPublic);
            Assert.True(stored.IsDiscoverable);
        }

        var defaultsResponse = await SendAuthorizedAsync(client, HttpMethod.Get, "/api/users/me/privacy", owner.AccessToken);
        Assert.Equal(HttpStatusCode.OK, defaultsResponse.StatusCode);
        var defaults = await defaultsResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.True(defaults.GetProperty("isProfilePublic").GetBoolean());
        Assert.True(defaults.GetProperty("isSubscriptionsPublic").GetBoolean());
        Assert.False(defaults.GetProperty("isLikedVideosPublic").GetBoolean());
        Assert.False(defaults.GetProperty("isWatchHistoryPublic").GetBoolean());
        Assert.True(defaults.GetProperty("isDiscoverable").GetBoolean());

        // Скрываем профиль.
        var updateResponse = await SendAuthorizedJsonAsync(client, HttpMethod.Put, "/api/users/me/privacy",
            owner.AccessToken, new
            {
                isProfilePublic = false,
                isSubscriptionsPublic = false,
                isLikedVideosPublic = true,
                isWatchHistoryPublic = true,
                isDiscoverable = false
            });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await updateResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.False(updated.GetProperty("isProfilePublic").GetBoolean());
        Assert.False(updated.GetProperty("isSubscriptionsPublic").GetBoolean());
        Assert.True(updated.GetProperty("isLikedVideosPublic").GetBoolean());
        Assert.True(updated.GetProperty("isWatchHistoryPublic").GetBoolean());
        Assert.False(updated.GetProperty("isDiscoverable").GetBoolean());

        // Другой пользователь не видит скрытый профиль и канал.
        var anonymousProfile = await client.GetAsync($"/api/user/{owner.UserId}");
        Assert.Equal(HttpStatusCode.NotFound, anonymousProfile.StatusCode);
        var viewerProfile = await SendAuthorizedAsync(client, HttpMethod.Get, $"/api/user/{owner.UserId}", viewer.AccessToken);
        Assert.Equal(HttpStatusCode.NotFound, viewerProfile.StatusCode);

        var ownerProfile = await SendAuthorizedAsync(client, HttpMethod.Get, $"/api/user/{owner.UserId}", owner.AccessToken);
        Assert.Equal(HttpStatusCode.OK, ownerProfile.StatusCode);

        var listResponse = await client.GetAsync("/api/user");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var list = await listResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.DoesNotContain(list.EnumerateArray(), u => u.GetProperty("id").GetGuid() == owner.UserId);
        Assert.Contains(list.EnumerateArray(), u => u.GetProperty("id").GetGuid() == viewer.UserId);

        var channelId = await GetChannelIdAsync(client, owner.AccessToken);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/channel/{channelId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedAsync(client, HttpMethod.Get,
            $"/api/channel/{channelId}", viewer.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAuthorizedAsync(client, HttpMethod.Get,
            $"/api/channel/{channelId}", owner.AccessToken)).StatusCode);

        // Владелец сохраняет доступ к собственным настройкам.
        var ownSettings = await SendAuthorizedAsync(client, HttpMethod.Get, "/api/users/me/privacy", owner.AccessToken);
        Assert.Equal(HttpStatusCode.OK, ownSettings.StatusCode);

        // Открытый профиль, но запрещён поиск: прямой доступ есть, в списке нет.
        var discoverableUpdate = await SendAuthorizedJsonAsync(client, HttpMethod.Put, "/api/users/me/privacy",
            owner.AccessToken, new { isProfilePublic = true, isDiscoverable = false });
        Assert.Equal(HttpStatusCode.OK, discoverableUpdate.StatusCode);

        var directProfile = await client.GetAsync($"/api/user/{owner.UserId}");
        Assert.Equal(HttpStatusCode.OK, directProfile.StatusCode);
        var listAfter = await (await client.GetAsync("/api/user")).Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.DoesNotContain(listAfter.EnumerateArray(), u => u.GetProperty("id").GetGuid() == owner.UserId);

        // Изменение настроек другого пользователя не затрагивает владельца.
        var viewerUpdate = await SendAuthorizedJsonAsync(client, HttpMethod.Put, "/api/users/me/privacy",
            viewer.AccessToken, new { isProfilePublic = false });
        Assert.Equal(HttpStatusCode.OK, viewerUpdate.StatusCode);

        var ownerSettingsAfter = await SendAuthorizedAsync(client, HttpMethod.Get, "/api/users/me/privacy", owner.AccessToken);
        var ownerSettingsJson = await ownerSettingsAfter.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.True(ownerSettingsJson.GetProperty("isProfilePublic").GetBoolean());
        Assert.False(ownerSettingsJson.GetProperty("isDiscoverable").GetBoolean());
    }

    [Fact]
    public async Task NotificationSettings_DefaultsAndPartialUpdate()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = false
        });

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/users/me/notifications/settings")).StatusCode);

        var user = await RegisterAsync(client, "notifyuser", "notify@example.com");

        var defaultsResponse = await SendAuthorizedAsync(client, HttpMethod.Get,
            "/api/users/me/notifications/settings", user.AccessToken);
        Assert.Equal(HttpStatusCode.OK, defaultsResponse.StatusCode);
        var defaults = await defaultsResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.True(defaults.GetProperty("newVideosFromSubscriptions").GetBoolean());
        Assert.True(defaults.GetProperty("commentReplies").GetBoolean());
        Assert.True(defaults.GetProperty("mentions").GetBoolean());
        Assert.True(defaults.GetProperty("newSubscribers").GetBoolean());
        Assert.True(defaults.GetProperty("liveStreamStarted").GetBoolean());
        Assert.True(defaults.GetProperty("systemNotifications").GetBoolean());
        Assert.True(defaults.GetProperty("inAppNotifications").GetBoolean());
        Assert.False(defaults.GetProperty("emailNotifications").GetBoolean());

        var updateResponse = await SendAuthorizedJsonAsync(client, HttpMethod.Put,
            "/api/users/me/notifications/settings", user.AccessToken, new
            {
                commentReplies = false,
                emailNotifications = true,
                newSubscribers = false
            });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await updateResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.False(updated.GetProperty("commentReplies").GetBoolean());
        Assert.True(updated.GetProperty("emailNotifications").GetBoolean());
        Assert.False(updated.GetProperty("newSubscribers").GetBoolean());
        Assert.True(updated.GetProperty("newVideosFromSubscriptions").GetBoolean());
        Assert.True(updated.GetProperty("mentions").GetBoolean());
        Assert.True(updated.GetProperty("inAppNotifications").GetBoolean());

        var persistedResponse = await SendAuthorizedAsync(client, HttpMethod.Get,
            "/api/users/me/notifications/settings", user.AccessToken);
        var persisted = await persistedResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.False(persisted.GetProperty("commentReplies").GetBoolean());
        Assert.True(persisted.GetProperty("emailNotifications").GetBoolean());
    }

    [Fact]
    public async Task Preferences_DefaultsPartialUpdate_AndValidation()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = false
        });

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/users/me/preferences")).StatusCode);

        var user = await RegisterAsync(client, "prefuser", "pref@example.com");

        var defaultsResponse = await SendAuthorizedAsync(client, HttpMethod.Get, "/api/users/me/preferences", user.AccessToken);
        Assert.Equal(HttpStatusCode.OK, defaultsResponse.StatusCode);
        var defaults = await defaultsResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal("dark", defaults.GetProperty("theme").GetString());
        Assert.Equal("ru", defaults.GetProperty("language").GetString());
        Assert.False(defaults.GetProperty("reduceMotion").GetBoolean());
        Assert.True(defaults.GetProperty("autoplayNextVideo").GetBoolean());
        Assert.True(defaults.GetProperty("autoplayPreviews").GetBoolean());
        Assert.Equal("auto", defaults.GetProperty("defaultVideoQuality").GetString());
        Assert.False(defaults.GetProperty("defaultSubtitlesEnabled").GetBoolean());
        Assert.False(defaults.GetProperty("previewSoundEnabled").GetBoolean());

        // Недопустимые значения.
        var badTheme = await SendAuthorizedJsonAsync(client, HttpMethod.Put, "/api/users/me/preferences",
            user.AccessToken, new { theme = "neon" });
        Assert.Equal(HttpStatusCode.BadRequest, badTheme.StatusCode);

        var badLanguage = await SendAuthorizedJsonAsync(client, HttpMethod.Put, "/api/users/me/preferences",
            user.AccessToken, new { language = "de" });
        Assert.Equal(HttpStatusCode.BadRequest, badLanguage.StatusCode);

        var badQuality = await SendAuthorizedJsonAsync(client, HttpMethod.Put, "/api/users/me/preferences",
            user.AccessToken, new { defaultVideoQuality = "4k" });
        Assert.Equal(HttpStatusCode.BadRequest, badQuality.StatusCode);

        // Валидные значения всех поддерживаемых тем.
        foreach (var theme in new[] { "dark", "light" })
        {
            var themeResponse = await SendAuthorizedJsonAsync(client, HttpMethod.Put, "/api/users/me/preferences",
                user.AccessToken, new { theme });
            Assert.Equal(HttpStatusCode.OK, themeResponse.StatusCode);
        }

        var updateResponse = await SendAuthorizedJsonAsync(client, HttpMethod.Put, "/api/users/me/preferences",
            user.AccessToken, new
            {
                theme = "Light",
                language = "RU",
                reduceMotion = true,
                autoplayNextVideo = false,
                autoplayPreviews = false,
                defaultVideoQuality = "1080p",
                defaultSubtitlesEnabled = true,
                previewSoundEnabled = true
            });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await updateResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal("light", updated.GetProperty("theme").GetString());
        Assert.Equal("ru", updated.GetProperty("language").GetString());
        Assert.True(updated.GetProperty("reduceMotion").GetBoolean());
        Assert.False(updated.GetProperty("autoplayNextVideo").GetBoolean());
        Assert.False(updated.GetProperty("autoplayPreviews").GetBoolean());
        Assert.Equal("1080p", updated.GetProperty("defaultVideoQuality").GetString());
        Assert.True(updated.GetProperty("defaultSubtitlesEnabled").GetBoolean());
        Assert.True(updated.GetProperty("previewSoundEnabled").GetBoolean());

        // Частичное обновление не сбрасывает остальные поля.
        var partialResponse = await SendAuthorizedJsonAsync(client, HttpMethod.Put, "/api/users/me/preferences",
            user.AccessToken, new { defaultVideoQuality = "720p" });
        Assert.Equal(HttpStatusCode.OK, partialResponse.StatusCode);
        var partial = await partialResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        Assert.Equal("720p", partial.GetProperty("defaultVideoQuality").GetString());
        Assert.Equal("light", partial.GetProperty("theme").GetString());
        Assert.True(partial.GetProperty("reduceMotion").GetBoolean());
    }

    [Theory]
    [InlineData("graphite")]
    [InlineData("aurora")]
    [InlineData("midnight")]
    [InlineData("ocean")]
    [InlineData("violet")]
    [InlineData("ember")]
    [InlineData("unknown")]
    public async Task Preferences_LegacyValuesReadAsDarkButCannotBeWritten(string legacyTheme)
    {
        await using var factory = new AuthApiFactory();
        using var client = WatchTestSupport.CreateClient(factory);
        var user = await RegisterAsync(client, "legacytheme", "theme@example.com");
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var preferences = await db.UserPreferences.SingleOrDefaultAsync(p => p.UserId == user.UserId);
            if (preferences == null)
            {
                preferences = UserPreferences.CreateDefault(user.UserId);
                db.UserPreferences.Add(preferences);
            }
            preferences.Theme = legacyTheme;
            preferences.ReduceMotion = true;
            await db.SaveChangesAsync();
        }

        const string path = "/api/users/me/preferences";
        var defaults = await WatchTestSupport.GetJsonAsync(client, path, user.AccessToken);
        Assert.Equal("dark", defaults.GetProperty("theme").GetString());
        Assert.True(defaults.GetProperty("reduceMotion").GetBoolean());

        var rejected = await SendAuthorizedJsonAsync(client, HttpMethod.Put, path, user.AccessToken,
            new { theme = legacyTheme });
        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);

        var updated = await SendAuthorizedJsonAsync(client, HttpMethod.Put, path, user.AccessToken,
            new { theme = "light" });
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var login = await LoginAsync(client, "theme@example.com", Password, "ThemeTest/1.0");
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var loginBody = await login.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        var restored = await WatchTestSupport.GetJsonAsync(client, path,
            loginBody.GetProperty("accessToken").GetString());
        Assert.Equal("light", restored.GetProperty("theme").GetString());
        Assert.True(restored.GetProperty("reduceMotion").GetBoolean());
    }

    [Fact]
    public void Preferences_MigrationGeneratesSqlWithoutConnectingToDatabase()
    {
        using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql("Host=localhost;Database=translation_only").Options);
        var sql = db.GetService<IMigrator>().GenerateScript(
            "20261223091443_CompleteUserNotifications",
            "20261226090000_UseGlobalThemeIdentifiers");

        Assert.Contains("UPDATE \"UserPreferences\"", sql);
        Assert.Contains("WHERE \"Theme\" NOT IN ('dark', 'light')", sql);
        Assert.Contains("SET DEFAULT 'dark'", sql);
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

    private static string? ReadClaim(string accessToken, string claim)
    {
        var parts = accessToken.Split('.');
        Assert.True(parts.Length >= 2);

        var payload = parts[1].Replace('-', '+').Replace('_', '/');
        payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');

        using var document = JsonDocument.Parse(Convert.FromBase64String(payload));
        return document.RootElement.TryGetProperty(claim, out var value) ? value.GetString() : null;
    }

    private static async Task<Guid> GetChannelIdAsync(HttpClient client, string accessToken)
    {
        var response = await SendAuthorizedAsync(client, HttpMethod.Get, "/api/channel/me", accessToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        return body.GetProperty("id").GetGuid();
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

    private static Task<HttpResponseMessage> LoginAsync(
        HttpClient client,
        string email,
        string password,
        string userAgent)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new { email, password })
        };
        request.Headers.UserAgent.ParseAdd(userAgent);
        return client.SendAsync(request);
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
