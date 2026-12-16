using Backend.Application.Common;
using Backend.Domain.Entities;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Helpers;

public class CommentHelper
{
    private readonly ApplicationDbContext _context;

    public CommentHelper(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<OperationResult<List<Comment>>> GetAllAsync()
    {
        var comments = await _context.Comments.ToListAsync();
        return OperationResult<List<Comment>>.Success(comments);
    }

    public async Task<OperationResult<Comment>> CreateAsync(Comment comment)
    {
        comment.Id = Guid.NewGuid();
        comment.CreatedAt = DateTime.UtcNow;
        comment.UpdatedAt = null;

        _context.Comments.Add(comment);
        await _context.SaveChangesAsync();

        return OperationResult<Comment>.Success(comment);
    }
}
