using System.Text.RegularExpressions;
using Backend.Application.Common;
using Backend.Application.Contracts.Channels;
using Backend.Domain.Entities;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Helpers;

public class ChannelHelper
{
    public const int MaxNameLength = 100;
    public const int MinSlugLength = 3;
    public const int MaxSlugLength = 50;

    private static readonly Regex SlugRegex = new(
        "^[a-z0-9]+(?:-[a-z0-9]+)*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private readonly ApplicationDbContext _context;

    public ChannelHelper(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<OperationResult<List<ChannelResponse>>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var channels = await _context.Channels
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return OperationResult<List<ChannelResponse>>.Success(
            channels.Select(ToResponse).ToList());
    }

    public async Task<OperationResult<ChannelResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var channel = await _context.Channels
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        if (channel == null)
        {
            return OperationResult<ChannelResponse>.NotFound();
        }

        return OperationResult<ChannelResponse>.Success(ToResponse(channel));
    }

    public async Task<OperationResult<ChannelResponse>> GetMeAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var channel = await _context.Channels
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.UserId == userId, cancellationToken);

        if (channel == null)
        {
            return OperationResult<ChannelResponse>.NotFound("Канал не найден");
        }

        return OperationResult<ChannelResponse>.Success(ToResponse(channel));
    }

    public async Task<OperationResult<ChannelResponse>> UpdateMeAsync(
        Guid userId,
        UpdateChannelRequest request,
        CancellationToken cancellationToken = default)
    {
        var name = request.Name?.Trim() ?? string.Empty;
        var slug = request.Slug?.Trim().ToLowerInvariant() ?? string.Empty;

        if (name.Length == 0)
        {
            return OperationResult<ChannelResponse>.BadRequest("Название канала обязательно");
        }

        if (name.Length > MaxNameLength)
        {
            return OperationResult<ChannelResponse>.BadRequest(
                $"Название канала должно содержать не более {MaxNameLength} символов");
        }

        if (slug.Length < MinSlugLength || slug.Length > MaxSlugLength)
        {
            return OperationResult<ChannelResponse>.BadRequest(
                $"Slug канала должен содержать от {MinSlugLength} до {MaxSlugLength} символов");
        }

        if (!SlugRegex.IsMatch(slug))
        {
            return OperationResult<ChannelResponse>.BadRequest(
                "Slug канала должен состоять из латинских букв, цифр и дефисов");
        }

        var channel = await _context.Channels
            .FirstOrDefaultAsync(c => c.UserId == userId, cancellationToken);

        if (channel == null)
        {
            return OperationResult<ChannelResponse>.NotFound("Канал не найден");
        }

        var slugTaken = await _context.Channels
            .AnyAsync(c => c.UserId != userId && c.Slug.ToLower() == slug, cancellationToken);

        if (slugTaken)
        {
            return OperationResult<ChannelResponse>.Conflict("Канал с таким slug уже существует");
        }

        channel.Name = name;
        channel.Slug = slug;

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            return OperationResult<ChannelResponse>.Conflict("Канал с таким slug уже существует");
        }

        return OperationResult<ChannelResponse>.Success(ToResponse(channel));
    }

    public async Task<OperationResult<ChannelStatsResponse>> GetMeStatsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var channelExists = await _context.Channels
            .AsNoTracking()
            .AnyAsync(c => c.UserId == userId, cancellationToken);

        if (!channelExists)
        {
            return OperationResult<ChannelStatsResponse>.NotFound("Канал не найден");
        }

        var videosCount = await _context.Videos
            .AsNoTracking()
            .CountAsync(v => v.AuthorId == userId, cancellationToken);

        var totalViews = await _context.Videos
            .AsNoTracking()
            .Where(v => v.AuthorId == userId)
            .SumAsync(v => (long?)v.ViewsCount, cancellationToken) ?? 0L;

        var commentsCount = await _context.Comments
            .AsNoTracking()
            .CountAsync(c => c.Video != null && c.Video.AuthorId == userId, cancellationToken);

        return OperationResult<ChannelStatsResponse>.Success(new ChannelStatsResponse
        {
            VideosCount = videosCount,
            TotalViews = totalViews,
            CommentsCount = commentsCount,
            AverageViews = videosCount == 0 ? 0 : (double)totalViews / videosCount
        });
    }

    private static ChannelResponse ToResponse(Channel channel)
    {
        return new ChannelResponse
        {
            Id = channel.Id,
            UserId = channel.UserId,
            Name = channel.Name,
            Slug = channel.Slug,
            AvatarUrl = channel.AvatarUrl
        };
    }
}
