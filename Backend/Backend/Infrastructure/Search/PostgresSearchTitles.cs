using Backend.Application.Search;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Backend.Infrastructure.Search;

internal sealed class PostgresSearchTitles(ApplicationDbContext db) : ISearchTitles
{
    // Prefilter with the existing full-document GIN index, then require a title hit.
    internal static readonly string Sql = $"""
        SELECT e."Title" AS "Value" FROM "Videos" e
        WHERE {SearchSources.PublicReady("e")}
          AND char_length(e."Title") BETWEEN 2 AND 160
          AND veyra_document(e."Title", e."Description") @@ {SearchSql.PrefixSql}
          AND veyra_document(e."Title", '') @@ {SearchSql.PrefixSql}
        ORDER BY e."ViewsCount" DESC, e."Id"
        LIMIT 20
        """;

    internal static object[] Parameters(SearchQuery query) => [
        new NpgsqlParameter("prefix", SearchSql.Prefix(query, false, 2)),
        new NpgsqlParameter("casePrefix", SearchSql.Prefix(query, true, 2))
    ];

    public async Task<IReadOnlyList<string>> FindAsync(SearchQuery query, CancellationToken token) =>
        await db.Database.SqlQueryRaw<string>(Sql, Parameters(query)).ToListAsync(token);
}
