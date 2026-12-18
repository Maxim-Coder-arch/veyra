using System.Text.Json;
using Backend.Application.Common;
using Backend.Application.Contracts.Auth;
using Backend.Application.Helpers;
using Backend.Controllers.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private const string RefreshTokenCookieName = "veyra_refresh_token";

    private const string RefreshTokenCookiePath = "/api/auth";

    private readonly AuthHelper _authHelper;

    private readonly IHostEnvironment _environment;

    public AuthController(AuthHelper authHelper, IHostEnvironment environment)
    {
        _authHelper = authHelper;

        _environment = environment;
    }

    [HttpPost("register")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        OperationResult<AuthSession> result = await _authHelper.RegisterAsync(request);

        return ToAuthActionResult(result);
    }

    [HttpPost("login")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        OperationResult<AuthSession> result = await _authHelper.LoginAsync(request);

        return ToAuthActionResult(result);
    }

    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Me()
    {
        Guid? userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        OperationResult<UserResponse> result = await _authHelper.GetCurrentUserAsync(userId.Value);

        return result.ToActionResult();
    }

    [HttpPost("refresh")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh()
    {
        string? refreshToken = Request.Cookies[RefreshTokenCookieName] ?? await ReadRefreshTokenFromBodyAsync();

        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            DeleteRefreshTokenCookie();

            return Unauthorized("Refresh token отсутствует");
        }

        OperationResult<AuthSession> result = await _authHelper.RefreshAsync(refreshToken);

        if (!result.IsSuccess)
        {
            DeleteRefreshTokenCookie();

            return result.ToActionResult();
        }

        SetRefreshTokenCookie(result.Data!.RefreshToken, result.Data.RefreshTokenExpiresAt);

        return Ok(result.Data.Response);
    }

    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Logout()
    {
        string? refreshToken = Request.Cookies[RefreshTokenCookieName] ?? await ReadRefreshTokenFromBodyAsync();

        if (string.IsNullOrWhiteSpace(refreshToken) && User.Identity?.IsAuthenticated != true)
        {
            return Unauthorized("Требуется авторизация или refresh token");
        }

        OperationResult result = await _authHelper.LogoutAsync(refreshToken);

        DeleteRefreshTokenCookie();

        return result.ToActionResult();
    }

    private async Task<string?> ReadRefreshTokenFromBodyAsync()
    {
        if (Request.ContentLength == 0 || !Request.HasJsonContentType())
        {
            return null;
        }

        try
        {
            RefreshTokenRequest? request = await Request.ReadFromJsonAsync<RefreshTokenRequest>();

            return request?.RefreshToken;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private IActionResult ToAuthActionResult(OperationResult<AuthSession> result)
    {
        if (!result.IsSuccess)
        {
            return result.ToActionResult();
        }

        AuthSession session = result.Data!;

        SetRefreshTokenCookie(session.RefreshToken, session.RefreshTokenExpiresAt);

        return Ok(session.Response);
    }

    private void SetRefreshTokenCookie(string refreshToken, DateTime expiresAt)
    {
        Response.Cookies.Append(RefreshTokenCookieName, refreshToken, new CookieOptions
        {
            HttpOnly = true,

            Secure = IsSecureCookie(),

            SameSite = SameSiteMode.Lax,

            Path = RefreshTokenCookiePath,

            Expires = expiresAt,

            IsEssential = true
        });
    }

    private void DeleteRefreshTokenCookie()
    {
        Response.Cookies.Delete(RefreshTokenCookieName, new CookieOptions
        {
            HttpOnly = true,

            Secure = IsSecureCookie(),

            SameSite = SameSiteMode.Lax,

            Path = RefreshTokenCookiePath
        });
    }

    private bool IsSecureCookie()
    {
        return Request.IsHttps || !_environment.IsDevelopment();
    }
}
