using Backend.Application.Contracts.Settings;
using Backend.Application.Contracts.Users;
using Backend.Application.Helpers;
using Backend.Controllers.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[Authorize]
[Route("api/users")]
public class UsersController : ControllerBase
{
    private readonly UserProfileHelper _profileHelper;
    private readonly AccountHelper _accountHelper;
    private readonly UserSettingsHelper _settingsHelper;

    public UsersController(
        UserProfileHelper profileHelper,
        AccountHelper accountHelper,
        UserSettingsHelper settingsHelper)
    {
        _profileHelper = profileHelper;
        _accountHelper = accountHelper;
        _settingsHelper = settingsHelper;
    }

    [HttpGet("me")]
    public async Task<IActionResult> GetMe(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _profileHelper.GetMeAsync(userId.Value);
        return result.ToActionResult();
    }

    [HttpPut("me")]
    public async Task<IActionResult> UpdateMe([FromBody] UpdateProfileRequest request)
    {
        var userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _profileHelper.UpdateMeAsync(userId.Value, request);
        return result.ToActionResult();
    }

    [HttpPost("me/avatar")]
    [RequestSizeLimit(UserProfileHelper.MaxAvatarSizeBytes + 64 * 1024)]
    public async Task<IActionResult> UploadAvatar([FromForm] IFormFile? file)
    {
        var userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        if (file == null || file.Length == 0)
        {
            return BadRequest("Файл не выбран");
        }

        if (file.Length > UserProfileHelper.MaxAvatarSizeBytes)
        {
            return BadRequest("Размер файла не должен превышать 3 МБ");
        }

        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer);

        var result = await _profileHelper.UploadAvatarAsync(userId.Value, buffer.ToArray());
        return result.ToActionResult();
    }

    [HttpGet("me/avatar")]
    public async Task<IActionResult> GetAvatar()
    {
        var userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _profileHelper.GetAvatarAsync(userId.Value);

        if (!result.IsSuccess || result.Data == null)
        {
            return result.ToActionResult();
        }

        // Запрещаем браузеру «угадывать» тип содержимого и исполнять аватар как HTML/JS.
        Response.Headers.XContentTypeOptions = "nosniff";

        return File(result.Data.Content, result.Data.ContentType);
    }

    [HttpDelete("me/avatar")]
    public async Task<IActionResult> DeleteAvatar()
    {
        var userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _profileHelper.DeleteAvatarAsync(userId.Value);
        return result.ToActionResult();
    }

    [AllowAnonymous]
    [HttpGet("{userId:guid}/avatar")]
    public async Task<IActionResult> GetUserAvatar(Guid userId, CancellationToken cancellationToken)
    {
        var result = await _profileHelper.GetPublicAvatarAsync(userId, User.GetUserId(), cancellationToken);

        if (!result.IsSuccess || result.Data == null)
        {
            return result.ToActionResult();
        }

        // Запрещаем браузеру «угадывать» тип содержимого и исполнять аватар как HTML/JS.
        Response.Headers.XContentTypeOptions = "nosniff";

        return File(result.Data.Content, result.Data.ContentType);
    }

    [HttpGet("me/account")]
    public async Task<IActionResult> GetAccount(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _accountHelper.GetAccountAsync(userId.Value, cancellationToken);
        return result.ToActionResult();
    }

    [HttpPut("me/account/password")]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _accountHelper.ChangePasswordAsync(
            userId.Value,
            User.GetSessionId(),
            request,
            cancellationToken);

        return result.ToActionResult();
    }

    [HttpPost("me/account/email")]
    public async Task<IActionResult> RequestEmailChange(
        [FromBody] ChangeEmailRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _accountHelper.RequestEmailChangeAsync(userId.Value, request, cancellationToken);
        return result.ToActionResult();
    }

    [HttpPost("me/account/email/confirm")]
    public async Task<IActionResult> ConfirmEmailChange(
        [FromBody] ConfirmEmailChangeRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _accountHelper.ConfirmEmailChangeAsync(userId.Value, request, cancellationToken);
        return result.ToActionResult();
    }

    [HttpGet("me/account/sessions")]
    public async Task<IActionResult> GetSessions(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _accountHelper.GetSessionsAsync(userId.Value, User.GetSessionId(), cancellationToken);
        return result.ToActionResult();
    }

    [HttpDelete("me/account/sessions")]
    public async Task<IActionResult> RevokeOtherSessions(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _accountHelper.RevokeOtherSessionsAsync(userId.Value, User.GetSessionId(), cancellationToken);
        return result.ToActionResult();
    }

    [HttpDelete("me/account")]
    public async Task<IActionResult> DeleteAccount(
        [FromBody] DeleteAccountRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _accountHelper.DeleteAccountAsync(userId.Value, request, cancellationToken);
        return result.ToActionResult();
    }

    [HttpGet("me/privacy")]
    public async Task<IActionResult> GetPrivacy(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _settingsHelper.GetPrivacyAsync(userId.Value, cancellationToken);
        return result.ToActionResult();
    }

    [HttpPut("me/privacy")]
    public async Task<IActionResult> UpdatePrivacy(
        [FromBody] UpdatePrivacySettingsRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _settingsHelper.UpdatePrivacyAsync(userId.Value, request, cancellationToken);
        return result.ToActionResult();
    }

    [HttpGet("me/notifications/settings")]
    public async Task<IActionResult> GetNotificationSettings(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _settingsHelper.GetNotificationsAsync(userId.Value, cancellationToken);
        return result.ToActionResult();
    }

    [HttpPut("me/notifications/settings")]
    public async Task<IActionResult> UpdateNotificationSettings(
        [FromBody] UpdateNotificationSettingsRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _settingsHelper.UpdateNotificationsAsync(userId.Value, request, cancellationToken);
        return result.ToActionResult();
    }

    [HttpGet("me/preferences")]
    public async Task<IActionResult> GetPreferences(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _settingsHelper.GetPreferencesAsync(userId.Value, cancellationToken);
        return result.ToActionResult();
    }

    [HttpPut("me/preferences")]
    public async Task<IActionResult> UpdatePreferences(
        [FromBody] UpdateUserPreferencesRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _settingsHelper.UpdatePreferencesAsync(userId.Value, request, cancellationToken);
        return result.ToActionResult();
    }
}
