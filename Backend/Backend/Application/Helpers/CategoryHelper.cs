using Backend.Application.Common;
using Backend.Domain.Entities;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Helpers;

public class CategoryHelper
{
    private readonly ApplicationDbContext _context;

    public CategoryHelper(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<OperationResult<List<Category>>> GetAllAsync()
    {
        var categories = await _context.Categories
            .Include(c => c.Videos)
            .ToListAsync();

        return OperationResult<List<Category>>.Success(categories);
    }
}
