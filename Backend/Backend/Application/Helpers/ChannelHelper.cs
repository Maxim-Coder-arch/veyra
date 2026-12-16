using Backend.Application.Common;
using Backend.Application.Contracts.Channels;
using Backend.Domain.Entities;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Helpers;

public class ChannelHelper
{
    private readonly ApplicationDbContext _context;

    public ChannelHelper(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<OperationResult<List<ChannelResponse>>> GetAllAsync()
    {
        var channels = await _context.Channels.ToListAsync();

        return OperationResult<List<ChannelResponse>>.Success(
            channels.Select(ToResponse).ToList());
    }

    public async Task<OperationResult<ChannelResponse>> GetByIdAsync(Guid id)
    {
        var channel = await _context.Channels
            .FirstOrDefaultAsync(c => c.Id == id);

        if (channel == null)
        {
            return OperationResult<ChannelResponse>.NotFound();
        }

        return OperationResult<ChannelResponse>.Success(ToResponse(channel));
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
