using Backend.Infrastructure.Persistence;
using Backend.Application.Contracts.Auth;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IPasswordHasher<User> _passwordHasher;

    public AuthController(
        ApplicationDbContext context,
        IPasswordHasher<User> passwordHasher)
    {
        _context = context;
        _passwordHasher = passwordHasher;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(Register register)
    {
        if (await _context.User.AnyAsync(u => u.Email == register.Email))
        {
            return BadRequest("Пользователь с такой почтой уже существует");
        }

        if (await _context.User.AnyAsync(u => u.Username == register.UserName))
        {
            return BadRequest("Пользователь с таким именем уже существует");
        }

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = register.Email,
            Username = register.UserName,
            DisplayName = register.DisplayName ?? register.UserName,
            CreatedAt = DateTime.UtcNow,
            Status = UserStatus.Active,
            Role = UserRole.User
        };

        user.PasswordHash = _passwordHasher.HashPassword(user, register.Password);

        _context.User.Add(user);
        await _context.SaveChangesAsync();

        return Ok(new { Message = "Пользователь успешно зарегистрирован" });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(Login login)
    {
        var user = await _context.User
            .FirstOrDefaultAsync(u => u.Email == login.Email);

        if (user == null)
        {
            return Unauthorized("Неверная почта или пароль");
        }

        var result = _passwordHasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            login.Password);

        if (result == PasswordVerificationResult.Failed)
        {
            return Unauthorized("Неверная почта или пароль");
        }

        user.LastLoginAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return Ok(new { Message = "Вход выполнен успешно" });
    }
}