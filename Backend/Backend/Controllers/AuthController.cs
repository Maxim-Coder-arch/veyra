using System.Text.Json;
using Backend.Application.Common;
using Backend.Application.Contracts.Auth;
using Backend.Application.Helpers;
using Backend.Controllers.Extensions;
using Backend.Infrastructure.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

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

    [EnableRateLimiting(RateLimitPolicies.Register)]
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        var result = await _authHelper.RegisterAsync(request, GetSessionInfo());
        return ToAuthActionResult(result);
    }

    [EnableRateLimiting(RateLimitPolicies.Login)]
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var result = await _authHelper.LoginAsync(request, GetSessionInfo());
        return ToAuthActionResult(result);
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> Me()
    {
        var userId = User.GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _authHelper.GetCurrentUserAsync(userId.Value);
        return result.ToActionResult();
    }

    [EnableRateLimiting(RateLimitPolicies.TokenRefresh)]
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh()
    {
        var refreshToken = Request.Cookies[RefreshTokenCookieName] ?? await ReadRefreshTokenFromBodyAsync();

        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            DeleteRefreshTokenCookie();
            return Unauthorized("Refresh token отсутствует");
        }

        var result = await _authHelper.RefreshAsync(refreshToken, GetSessionInfo());

        if (!result.IsSuccess)
        {
            DeleteRefreshTokenCookie();
            return result.ToActionResult();
        }

        SetRefreshTokenCookie(result.Data!.RefreshToken, result.Data.RefreshTokenExpiresAt);
        return Ok(result.Data.Response);
    }

    [EnableRateLimiting(RateLimitPolicies.TokenRefresh)]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        var refreshToken = Request.Cookies[RefreshTokenCookieName] ?? await ReadRefreshTokenFromBodyAsync();

        if (string.IsNullOrWhiteSpace(refreshToken) && User.Identity?.IsAuthenticated != true)
        {
            return Unauthorized("Требуется авторизация или refresh token");
        }

        var result = string.IsNullOrWhiteSpace(refreshToken)
            ? await LogoutCurrentSessionAsync()
            : await _authHelper.LogoutAsync(refreshToken);

        DeleteRefreshTokenCookie();
        return result.ToActionResult();
    }

    private Task<OperationResult> LogoutCurrentSessionAsync()
    {
        var userId = User.GetUserId();
        var sessionId = User.GetSessionId();

        if (userId == null || sessionId == null)
        {
            return Task.FromResult(OperationResult.Success("╨Т╤Л╤Е╨╛╨┤ ╨▓╤Л╨┐╨╛╨╗╨╜╨╡╨╜"));
        }

        return _authHelper.LogoutSessionAsync(userId.Value, sessionId.Value);
    }

    private SessionInfo GetSessionInfo()
    {
        var userAgent = Request.Headers.UserAgent.ToString();
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();

        return new SessionInfo(
            string.IsNullOrWhiteSpace(userAgent) ? null : userAgent,
            string.IsNullOrWhiteSpace(ipAddress) ? null : ipAddress);
    }

    private async Task<string?> ReadRefreshTokenFromBodyAsync()
    {
        if (Request.ContentLength == 0 || !Request.HasJsonContentType())
        {
            return null;
        }

        try
        {
            var request = await Request.ReadFromJsonAsync<RefreshTokenRequest>();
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

        var session = result.Data!;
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
