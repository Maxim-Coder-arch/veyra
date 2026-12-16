using Backend.Application.Common;
using Backend.Domain.Entities;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Helpers;

public class VideoHelper
{
    private readonly ApplicationDbContext _context;

    public VideoHelper(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<OperationResult<List<Video>>> GetAllAsync()
    {
        var videos = await _context.Videos
            .Include(v => v.Category)
            .ToListAsync();

        return OperationResult<List<Video>>.Success(videos);
    }

    public async Task<OperationResult<Video>> CreateAsync(Video video)
    {
        video.Id = Guid.NewGuid();
        video.CreatedAt = DateTime.UtcNow;
        video.ViewsCount = 0;

        _context.Videos.Add(video);
        await _context.SaveChangesAsync();

        return OperationResult<Video>.Created(video);
    }
}
