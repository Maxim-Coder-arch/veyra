using System.Security.Cryptography;
using System.Text;
using Backend.Application.Search;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Search;

internal sealed class PostgresSearchStatistics(ApplicationDbContext db) : ISearchStatistics
{
    // One lock per first digest byte, at most 256 * 64 aggregate rows.
    internal const int BucketCapacity = 64;
    private const int LockNamespace = 1953654129;
    private const int HalfLifeDays = 7;

    public Task IncrementAsync(string normalized, bool isPublic, CancellationToken token)
    {
        var digest = SHA256.HashData(Encoding.UTF8.GetBytes(normalized));
        var key = Convert.ToHexString(digest);
        var bucket = (int)digest[0];
        var display = isPublic ? normalized : null;

        return db.Database.CreateExecutionStrategy().ExecuteAsync(async ct =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT pg_advisory_xact_lock({LockNamespace}, {bucket})", ct);
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO "SearchQueryStatistics" AS s
                    ("QueryKey", "Bucket", "PublicQuery", "Executions", "Score", "LastUsedAt")
                VALUES ({key}, {bucket}, {display}, 1, 1, clock_timestamp())
                ON CONFLICT ("QueryKey") DO UPDATE SET
                    "Executions" = s."Executions" + 1,
                    "PublicQuery" = coalesce(EXCLUDED."PublicQuery", s."PublicQuery"),
                    "Score" = 1 + s."Score" * power(0.5::float8,
                        greatest(0, extract(epoch FROM EXCLUDED."LastUsedAt" - s."LastUsedAt"))::float8
                        / (86400 * {HalfLifeDays})),
                    "LastUsedAt" = EXCLUDED."LastUsedAt"
                """, ct);
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                DELETE FROM "SearchQueryStatistics" WHERE "QueryKey" IN (
                    SELECT "QueryKey" FROM "SearchQueryStatistics" WHERE "Bucket" = {bucket}
                    ORDER BY "LastUsedAt" DESC, "QueryKey" OFFSET {BucketCapacity})
                """, ct);
            await transaction.CommitAsync(ct);
        }, token);
    }

    public async Task<IReadOnlyList<string>> PopularAsync(string prefix, int limit, CancellationToken token) =>
        await db.Database.SqlQuery<string>($"""
            SELECT "PublicQuery" AS "Value" FROM "SearchQueryStatistics"
            WHERE "Executions" >= 3 AND starts_with("PublicQuery", {prefix})
              AND "LastUsedAt" >= now() - interval '30 days'
            ORDER BY "Score" * power(0.5::float8,
                extract(epoch FROM now() - "LastUsedAt")::float8 / (86400 * {HalfLifeDays})) DESC,
                "LastUsedAt" DESC, "QueryKey"
            LIMIT {limit}
            """).ToListAsync(token);
}
