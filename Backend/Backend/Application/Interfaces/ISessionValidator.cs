namespace Backend.Application.Interfaces;

/// <summary>
/// Проверяет, что сессия (цепочка refresh-токенов) пользователя ещё активна.
/// Используется при валидации access-токена, чтобы отозванные сессии
/// переставали работать, не дожидаясь истечения срока действия JWT.
/// </summary>
public interface ISessionValidator
{
    Task<bool> IsSessionActiveAsync(
        Guid userId,
        Guid sessionId,
        CancellationToken cancellationToken = default);
}
