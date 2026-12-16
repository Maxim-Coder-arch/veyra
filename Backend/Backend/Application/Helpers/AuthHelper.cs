using Backend.Application.Common;
using Backend.Application.Contracts.Auth;
using Backend.Domain.Entities;
using Backend.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Helpers;

public class AuthHelper
{
    private readonly ApplicationDbContext _context;
    private readonly IPasswordHasher<User> _passwordHasher;

    public AuthHelper(
        ApplicationDbContext context,
        IPasswordHasher<User> passwordHasher)
    {
        _context = context;
        _passwordHasher = passwordHasher;
    }

    public async Task<OperationResult> RegisterAsync(RegisterRequest register)
    {
        if (await _context.User.AnyAsync(u => u.Email == register.Email))
        {
            return OperationResult.BadRequest("Пользователь с такой почтой уже существует");
        }

        if (await _context.User.AnyAsync(u => u.Username == register.UserName))
        {
            return OperationResult.BadRequest("Пользователь с таким именем уже существует");
        }

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = register.Email,
            Username = register.UserName,
            DisplayName = register.DisplayName ?? register.UserName,
            CreatedAt = DateTime.UtcNow
        };

        user.PasswordHash = _passwordHasher.HashPassword(user, register.Password);

        user.Channel = new Channel
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Name = user.DisplayName,
            Slug = user.Username
        };

        _context.User.Add(user);
        await _context.SaveChangesAsync();

        return OperationResult.Success("Пользователь успешно зарегистрирован");
    }

    public async Task<OperationResult> LoginAsync(LoginRequest login)
    {
        var user = await _context.User
            .FirstOrDefaultAsync(u => u.Email == login.Email);

        if (user == null || user.PasswordHash == null)
        {
            return OperationResult.Unauthorized("Неверная почта или пароль");
        }

        var result = _passwordHasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            login.Password);

        if (result == PasswordVerificationResult.Failed)
        {
            return OperationResult.Unauthorized("Неверная почта или пароль");
        }

        user.LastLoginAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return OperationResult.Success("Вход выполнен успешно");
    }
}
