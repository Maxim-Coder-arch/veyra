using Backend.Application.Common;
using Backend.Application.Contracts.Videos;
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

    public async Task<OperationResult<List<VideoResponse>>> GetAllAsync()
    {
        List<Video> videos = await _context.Videos.ToListAsync();

        return OperationResult<List<VideoResponse>>.Success(videos.Select(ToResponse).ToList());
    }

    public async Task<OperationResult<VideoResponse>> GetByIdAsync(Guid id)
    {
        Video? video = await _context.Videos.FirstOrDefaultAsync(v => v.Id == id);

        if (video == null)
        {
            return OperationResult<VideoResponse>.NotFound();
        }

        return OperationResult<VideoResponse>.Success(ToResponse(video));
    }

    public async Task<OperationResult<VideoResponse>> CreateAsync(CreateVideoRequest request, Guid authorId)
    {
        Video video = new Video
        {
            Id = Guid.NewGuid(),

            Title = request.Title,

            Description = request.Description,

            VideoUrl = request.VideoUrl,

            ThumbnaiUrl = request.ThumbnailUrl,

            CategoryId = request.CategoryId,

            AuthorId = authorId,

            ViewsCount = 0,

            CreatedAt = DateTime.UtcNow
        };

        _context.Videos.Add(video);

        await _context.SaveChangesAsync();

        return OperationResult<VideoResponse>.Created(ToResponse(video));
    }

    private static VideoResponse ToResponse(Video video)
    {
        return new VideoResponse
        {
            Id = video.Id,

            Title = video.Title,

            Description = video.Description,

            VideoUrl = video.VideoUrl,

            ThumbnailUrl = video.ThumbnaiUrl,

            AuthorId = video.AuthorId,

            CategoryId = video.CategoryId,

            ViewsCount = video.ViewsCount,

            CreatedAt = video.CreatedAt
        };
    }
}
