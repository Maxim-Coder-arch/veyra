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

    public UsersController(UserProfileHelper profileHelper)
    {
        _profileHelper = profileHelper;
    }

    [HttpGet("me")]
    public async Task<IActionResult> GetMe()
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
}
