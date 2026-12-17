using Backend.Application.Interfaces;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Authentication;

/// <summary>
/// Сессия представлена цепочкой refresh-токенов: при ротации старый токен
/// получает RevokedAt и ReplacedByTokenId, новый — активный. Сессия активна,
/// пока цепочка заканчивается неотозванным и неистёкшим токеном.
/// Явный отзыв (logout, смена пароля, отзыв сессий) не создаёт замену,
/// поэтому вся цепочка считается завершённой.
/// </summary>
public class SessionValidator : ISessionValidator
{
    private const int MaxChainLength = 16;

    private readonly ApplicationDbContext _context;

    public SessionValidator(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<bool> IsSessionActiveAsync(
        Guid userId,
        Guid sessionId,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var currentId = sessionId;

        for (var i = 0; i < MaxChainLength; i++)
        {
            var token = await _context.RefreshTokens
                .AsNoTracking()
                .Where(t => t.Id == currentId && t.UserId == userId)
                .Select(t => new
                {
                    t.RevokedAt,
                    t.ExpiresAt,
                    t.ReplacedByTokenId
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (token == null)
            {
                return false;
            }

            if (token.RevokedAt == null)
            {
                return token.ExpiresAt > now;
            }

            // Отозван без замены — сессия завершена явно (logout, смена пароля, отзыв сессий).
            if (token.ReplacedByTokenId == null)
            {
                return false;
            }

            currentId = token.ReplacedByTokenId.Value;
        }

        return false;
    }
}
