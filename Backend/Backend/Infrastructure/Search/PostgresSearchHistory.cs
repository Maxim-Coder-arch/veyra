using Backend.Application.Search;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Search;

internal sealed class PostgresSearchHistory(ApplicationDbContext db) : ISearchHistoryStore
{
    public async Task<IReadOnlyList<HistoryItem>> ReadAsync(Guid userId, CancellationToken token) =>
        await db.SearchHistory.Where(row => row.UserId == userId)
            .OrderByDescending(row => row.LastUsedAt).ThenBy(row => row.Id)
            .Take(SearchHistory.Capacity)
            .Select(row => new HistoryItem(row.Id, row.Query, row.LastUsedAt))
            .ToListAsync(token);

    public Task SaveAsync(Guid userId, string original, string normalized, CancellationToken token) =>
        WithUserLockAsync(userId, async ct =>
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO "SearchHistory" ("Id", "UserId", "Query", "NormalizedQuery", "LastUsedAt")
                VALUES ({Guid.NewGuid()}, {userId}, {original}, {normalized}, clock_timestamp())
                ON CONFLICT ("UserId", "NormalizedQuery")
                DO UPDATE SET "Query" = EXCLUDED."Query", "LastUsedAt" = EXCLUDED."LastUsedAt"
                """, ct);

            return await db.Database.ExecuteSqlInterpolatedAsync($"""
                DELETE FROM "SearchHistory" WHERE "Id" IN (
                    SELECT "Id" FROM "SearchHistory" WHERE "UserId" = {userId}
                    ORDER BY "LastUsedAt" DESC, "Id" OFFSET {SearchHistory.Capacity})
                """, ct);
        }, token);

    public Task<int> DeleteAsync(Guid userId, Guid? id, CancellationToken token) =>
        WithUserLockAsync(userId, ct => db.SearchHistory
            .Where(row => row.UserId == userId && (id == null || row.Id == id))
            .ExecuteDeleteAsync(ct), token);

    // Every writer takes the same account lock before reading or pruning its ten slots.
    private Task<int> WithUserLockAsync(Guid userId, Func<CancellationToken, Task<int>> write, CancellationToken token) =>
        db.Database.CreateExecutionStrategy().ExecuteAsync(async ct =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"""SELECT "Id" FROM "User" WHERE "Id" = {userId} FOR NO KEY UPDATE""", ct);
            var count = await write(ct);
            await transaction.CommitAsync(ct);
            return count;
        }, token);
}
