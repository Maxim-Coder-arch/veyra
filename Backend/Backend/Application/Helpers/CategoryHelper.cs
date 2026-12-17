using Backend.Application.Common;
using Backend.Application.Contracts.Categories;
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

    public async Task<OperationResult<List<CategoryResponse>>> GetAllAsync()
    {
        List<Category> categories = await _context.Categories.ToListAsync();

        return OperationResult<List<CategoryResponse>>.Success(categories.Select(ToResponse).ToList());
    }

    private static CategoryResponse ToResponse(Category category)
    {
        return new CategoryResponse
        {
            Id = category.Id,

            Name = category.Name,

            Description = category.Description
        };
    }
}
