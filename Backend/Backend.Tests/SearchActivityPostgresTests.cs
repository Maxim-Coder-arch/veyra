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
}
