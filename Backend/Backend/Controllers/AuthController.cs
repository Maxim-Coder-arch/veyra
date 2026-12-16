using Backend.Application.Contracts.Auth;
using Backend.Application.Helpers;
using Backend.Controllers.Extensions;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AuthHelper _authHelper;

    public AuthController(AuthHelper authHelper)
    {
        _authHelper = authHelper;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest register)
    {
        var result = await _authHelper.RegisterAsync(register);
        return result.ToActionResult();
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest login)
    {
        var result = await _authHelper.LoginAsync(login);
        return result.ToActionResult();
    }
}
