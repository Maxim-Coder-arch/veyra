using Backend.Infrastructure.Persistence;
using Backend.Infrastructure.Search;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit;

namespace Backend.Tests;

public sealed class SearchActivityPostgresTests
{
    private const string Variable = "VEYRA_SEARCH_SCRATCH_POSTGRES";

    private sealed class ScratchFactAttribute : FactAttribute
    {
        public ScratchFactAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(Variable)))
                Skip = "Requires an isolated PostgreSQL test instance with schema creation privileges.";
        }
    }

    // A private fixture schema shared by concurrent connections. Never starts the API or runs migrations.
    private sealed class Fixture : IAsyncDisposable
    {
        private readonly string schema = "activity_test_" + Guid.NewGuid().ToString("N");
        public readonly Guid Owner = Guid.NewGuid();
        public readonly Guid Other = Guid.NewGuid();

        public ApplicationDbContext Open()
        {
            var connection = new NpgsqlConnectionStringBuilder(Environment.GetEnvironmentVariable(Variable))
            {
                SearchPath = schema,
                Pooling = false
            };
            return new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseNpgsql(connection.ConnectionString, options => options.EnableRetryOnFailure()).Options);
        }

        public async Task InitializeAsync()
        {
            await using var db = Open();
            await db.Database.ExecuteSqlRawAsync("CREATE SCHEMA " + schema);
            await db.Database.ExecuteSqlRawAsync("""
                CREATE UNLOGGED TABLE "User" ("Id" uuid PRIMARY KEY);
                CREATE UNLOGGED TABLE "SearchHistory" (
                    "Id" uuid PRIMARY KEY, "UserId" uuid REFERENCES "User" ON DELETE CASCADE,
                    "Query" text, "NormalizedQuery" text, "LastUsedAt" timestamptz,
                    UNIQUE ("UserId", "NormalizedQuery"));
                CREATE UNLOGGED TABLE "SearchQueryStatistics" (
                    "QueryKey" text PRIMARY KEY, "Bucket" int, "PublicQuery" text,
                    "Executions" bigint, "Score" float8, "LastUsedAt" timestamptz);
                """);
            await db.Database.ExecuteSqlInterpolatedAsync($"""INSERT INTO "User" VALUES ({Owner}), ({Other})""");
        }

        public async ValueTask DisposeAsync()
        {
            await using var db = Open();
            await db.Database.ExecuteSqlRawAsync("DROP SCHEMA IF EXISTS " + schema + " CASCADE");
        }
    }

    [ScratchFact]
    public async Task Serializes_account_writers_and_scopes_all_removals()
    {
        await using var fixture = new Fixture();
        await fixture.InitializeAsync();
        await using var db = fixture.Open();
        var store = new PostgresSearchHistory(db);
        var owner = fixture.Owner;
        await store.SaveAsync(owner, "Minecraft", "minecraft", default);
        var id = Assert.Single(await store.ReadAsync(owner, default)).Id;
        await store.SaveAsync(owner, "майнкрафт", "майнкрафт", default);
        await store.SaveAsync(owner, "  MINEcraft ", "minecraft", default);
        var rows = await store.ReadAsync(owner, default);
        Assert.Equal(2, rows.Count);
        Assert.Equal(id, rows[0].Id);
        Assert.Equal("  MINEcraft ", rows[0].Query);
        Assert.Equal(0, await store.DeleteAsync(fixture.Other, id, default));
        Assert.Equal(1, await store.DeleteAsync(owner, id, default));
        Assert.Equal(0, await store.DeleteAsync(owner, id, default));
        await store.SaveAsync(fixture.Other, "other", "other", default);

        await Task.WhenAll(Enumerable.Range(0, 30).Select(async i =>
        {
            await using var writer = fixture.Open();
            var text = $"item{i % 15}";
            await new PostgresSearchHistory(writer).SaveAsync(owner, text, text, default);
        }));
        Assert.Equal(10, await db.SearchHistory.CountAsync(row => row.UserId == owner));
        Assert.Equal(10, (await store.ReadAsync(owner, default)).Select(row => row.Query).Distinct().Count());
        Assert.Equal(10, await store.DeleteAsync(owner, null, default));
        Assert.Empty(await store.ReadAsync(owner, default));
        Assert.Single(await store.ReadAsync(fixture.Other, default));
    }

    [ScratchFact]
    public async Task Counts_concurrent_queries_decays_old_activity_and_caps_buckets()
    {
        await using var fixture = new Fixture();
        await fixture.InitializeAsync();
        await using var db = fixture.Open();
        var store = new PostgresSearchStatistics(db);
        await Task.WhenAll(Enumerable.Range(0, 20).Select(async i =>
        {
            await using var writer = fixture.Open();
            var text = Application.Search.SearchNormalizer.Normalize(i % 2 == 0 ? "Minecraft" : " minecraft ")!.Text;
            await new PostgresSearchStatistics(writer).IncrementAsync(text, true, default);
        }));
        var row = await db.SearchQueryStatistics.AsNoTracking().SingleAsync();
        Assert.Equal(20, row.Executions);
        Assert.Equal("minecraft", Assert.Single(await store.PopularAsync("mine", 10, default)));
        Assert.Empty(await store.PopularAsync("other", 10, default));
        await db.Database.ExecuteSqlRawAsync("""
            UPDATE "SearchQueryStatistics" SET "LastUsedAt" = now() - interval '29 days'
            """);
        for (var i = 0; i < 3; i++)
        {
            await store.IncrementAsync("mines", true, default);
            await store.IncrementAsync("mine confidential", false, default);
        }
        Assert.Equal(new[] { "mines", "minecraft" }, await store.PopularAsync("mine", 10, default));
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "SearchQueryStatistics" ("QueryKey","Bucket","Executions","Score","LastUsedAt")
            SELECT i::text, {row.Bucket}, 1, 1, now() - interval '60 days'
            FROM generate_series(1, {PostgresSearchStatistics.BucketCapacity}) i
            """);
        await store.IncrementAsync("minecraft", true, default);
        Assert.Equal(PostgresSearchStatistics.BucketCapacity,
            await db.SearchQueryStatistics.CountAsync(item => item.Bucket == row.Bucket));
        var updated = await db.SearchQueryStatistics.SingleAsync(item => item.QueryKey == row.QueryKey);
        Assert.Equal(21, updated.Executions);
        Assert.InRange(updated.Score, 2, 3);
    }
}
