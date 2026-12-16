using Backend.Application.Common;
using Backend.Application.Contracts.Users;
using Backend.Domain.Entities;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Helpers;

public class UserHelper
{
    private readonly ApplicationDbContext _context;

    public UserHelper(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<OperationResult<List<UserResponse>>> GetAllAsync()
    {
        var users = await _context.User.ToListAsync();

        return OperationResult<List<UserResponse>>.Success(
            users.Select(ToResponse).ToList());
    }

    public async Task<OperationResult<UserResponse>> GetByIdAsync(Guid id)
    {
        var user = await _context.User
            .FirstOrDefaultAsync(u => u.Id == id);

        if (user == null)
        {
            return OperationResult<UserResponse>.NotFound();
        }

        return OperationResult<UserResponse>.Success(ToResponse(user));
    }

    private static UserResponse ToResponse(User user)
    {
        return new UserResponse
        {
            Id = user.Id,
            Username = user.Username,
            DisplayName = user.DisplayName,
            AvatarUrl = user.AvatarUrl,
            Description = user.Description,
            CreatedAt = user.CreatedAt
        };
    }
}
