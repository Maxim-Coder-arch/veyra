using Backend.Application.Common;

namespace Backend.Application.Search;

public sealed record HistoryItem(Guid Id, string Query, DateTime LastUsedAt);

public interface ISearchHistoryStore
{
    Task<IReadOnlyList<HistoryItem>> ReadAsync(Guid userId, CancellationToken token);
    Task SaveAsync(Guid userId, string original, string normalized, CancellationToken token);
    Task<int> DeleteAsync(Guid userId, Guid? id, CancellationToken token);
}

public sealed class SearchHistory(ISearchHistoryStore store, ILogger<SearchHistory> logger)
{
    public const int Capacity = 10;

    public async Task<OperationResult<IReadOnlyList<HistoryItem>>> ReadAsync(Guid userId, CancellationToken token)
    {
        try
        {
            return OperationResult<IReadOnlyList<HistoryItem>>.Success(await store.ReadAsync(userId, token));
        }
        catch (Exception ex) when (!token.IsCancellationRequested)
        {
            logger.LogError("Search history read failed ({ErrorType})", ex.GetType().Name);
            return OperationResult<IReadOnlyList<HistoryItem>>.ServiceUnavailable("История временно недоступна.");
        }
    }

    public async Task<OperationResult> DeleteAsync(Guid userId, Guid? id, CancellationToken token)
    {
        if (id == Guid.Empty) return OperationResult.BadRequest("Некорректный идентификатор.");
        try
        {
            var removed = await store.DeleteAsync(userId, id, token);
            return id.HasValue && removed == 0
                ? OperationResult.NotFound("Запись не найдена.")
                : OperationResult.Success();
        }
        catch (Exception ex) when (!token.IsCancellationRequested)
        {
            logger.LogError("Search history deletion failed ({ErrorType})", ex.GetType().Name);
            return OperationResult.ServiceUnavailable("История временно недоступна.");
        }
    }
}
