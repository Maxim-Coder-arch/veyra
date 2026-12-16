using Backend.Application.Common;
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

    public async Task<OperationResult<List<Channel>>> GetAllAsync()
    {
        var channels = await _context.Channels
            .Include(c => c.User)
            .ToListAsync();

        return OperationResult<List<Channel>>.Success(channels);
    }

    public async Task<OperationResult<Channel>> GetByIdAsync(Guid id)
    {
        var channel = await _context.Channels
            .Include(c => c.User)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (channel == null)
        {
            return OperationResult<Channel>.NotFound();
        }

        return OperationResult<Channel>.Success(channel);
    }
}
