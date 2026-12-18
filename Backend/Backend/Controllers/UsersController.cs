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
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMe()
    {
        Guid? userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        Application.Common.OperationResult<UserProfileResponse> result = await _profileHelper.GetMeAsync(userId.Value);

        return result.ToActionResult();
    }

    [HttpPut("me")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> UpdateMe([FromBody] UpdateProfileRequest request)
    {
        Guid? userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        Application.Common.OperationResult<UserProfileResponse> result = await _profileHelper.UpdateMeAsync(userId.Value, request);

        return result.ToActionResult();
    }

    [HttpPost("me/avatar")]
    [RequestSizeLimit(UserProfileHelper.MaxAvatarSizeBytes + 64 * 1024)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> UploadAvatar([FromForm] IFormFile? file)
    {
        Guid? userId = User.GetUserId();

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

        using MemoryStream buffer = new MemoryStream();

        await file.CopyToAsync(buffer);

        Application.Common.OperationResult<UserProfileResponse> result = await _profileHelper.UploadAvatarAsync(userId.Value, buffer.ToArray());

        return result.ToActionResult();
    }

    [HttpGet("me/avatar")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAvatar()
    {
        Guid? userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        Application.Common.OperationResult<UserAvatarFile> result = await _profileHelper.GetAvatarAsync(userId.Value);

        if (!result.IsSuccess || result.Data == null)
        {
            return result.ToActionResult();
        }

        return File(result.Data.Content, result.Data.ContentType);
    }

    [HttpDelete("me/avatar")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteAvatar()
    {
        Guid? userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        Application.Common.OperationResult<UserProfileResponse> result = await _profileHelper.DeleteAvatarAsync(userId.Value);

        return result.ToActionResult();
    }
}
