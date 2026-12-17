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

    public async Task<OperationResult<List<UserResponse>>> GetAllAsync(
        Guid? viewerId = null,
        CancellationToken cancellationToken = default)
    {
        // В публичном каталоге видны только пользователи с открытым профилем,
        // разрешившие поиск; владелец всегда видит себя.
        var query = _context.User
            .AsNoTracking()
            .Where(u => u.PrivacySettings == null ||
                        (u.PrivacySettings.IsProfilePublic && u.PrivacySettings.IsDiscoverable) ||
                        (viewerId != null && u.Id == viewerId));

        var users = await query.ToListAsync(cancellationToken);

        return OperationResult<List<UserResponse>>.Success(
            users.Select(ToResponse).ToList());
    }

    public async Task<OperationResult<UserResponse>> GetByIdAsync(
        Guid id,
        Guid? viewerId = null,
        CancellationToken cancellationToken = default)
    {
        var user = await _context.User
            .AsNoTracking()
            .Include(u => u.PrivacySettings)
            .FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

        if (user == null)
        {
            return OperationResult<UserResponse>.NotFound();
        }

        var isOwner = viewerId == id;
        if (!isOwner && user.PrivacySettings is { IsProfilePublic: false })
        {
            // Скрытый профиль не отличаем от несуществующего.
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
            AvatarUrl = UserProfileHelper.NormalizeAvatarUrl(user.Id, user.AvatarUrl),
            Description = user.Description,
            CreatedAt = user.CreatedAt
        };
    }
}
