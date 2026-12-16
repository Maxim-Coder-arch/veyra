using Backend.Application.Common;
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

    public async Task<OperationResult<List<User>>> GetAllAsync()
    {
        var users = await _context.User
            .Include(u => u.Channel)
            .ToListAsync();

        return OperationResult<List<User>>.Success(users);
    }

    public async Task<OperationResult<User>> GetByIdAsync(Guid id)
    {
        var user = await _context.User
            .Include(u => u.Channel)
            .FirstOrDefaultAsync(u => u.Id == id);

        if (user == null)
        {
            return OperationResult<User>.NotFound();
        }

        return OperationResult<User>.Success(user);
    }
}
