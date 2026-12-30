using Backend.Application.Search;
using Npgsql;

namespace Backend.Infrastructure.Search;

// Only internal SQL fragments are composed here. All request data travels as parameters.
internal sealed record SearchSql(string Table, string Title, string Details, string Visibility,
    string Popularity, string Related = "", string AliasMatch = "false", SearchType Type = SearchType.Category)
{
    // In LC_CTYPE=C the existing GIN document retains Cyrillic capitals. Expand the
    // query per word instead of scanning the catalog with a function on every row.
    internal static string Prefix(SearchQuery query, bool preserveCase, int minLength = 3) =>
        string.Join(" & ", query.Terms.Select((term, index) =>
        {
            var suffix = index == query.Terms.Length - 1 && term.Length >= minLength ? ":*" : "";
            string Lexeme(string value) => "'" + value + "'" + suffix;
            if (!preserveCase || !term.Any(c => c is >= 'а' and <= 'я')) return Lexeme(term);
            var variants = new[] { term, char.ToUpperInvariant(term[0]) + term[1..], term.ToUpperInvariant() };
            return "(" + string.Join(" | ", variants.Distinct().Select(Lexeme)) + ")";
        }));

    internal const string PrefixSql = """
        to_tsquery('simple', CASE WHEN lower('А') = 'а' THEN veyra_search_text(@prefix)
                                  ELSE veyra_search_text(@casePrefix) END)
        """;

    internal static object[] Parameters(SearchQuery query, int limit, Guid[]? seen = null)
    {
        return [
            new NpgsqlParameter("input", query.Text),
            new NpgsqlParameter("words", string.Join(' ', query.Terms)),
            new NpgsqlParameter("prefix", Prefix(query, false)),
            new NpgsqlParameter("casePrefix", Prefix(query, true)),
            new NpgsqlParameter("alternate", query.Alternate ?? ""),
            new NpgsqlParameter("fuzzy", query.AllowFuzzy),
            new NpgsqlParameter("asOf", query.AsOf),
            new NpgsqlParameter("since", query.Options.Since(query.AsOf) ?? query.AsOf),
            new NpgsqlParameter("seen", seen ?? Array.Empty<Guid>()),
            new NpgsqlParameter("take", limit)
        ];
    }

    private string Filter(SearchOptions options)
    {
        if (Type is not (SearchType.Video or SearchType.Short)) return Visibility;
        var period = options.Period == SearchPeriod.All ? "" :
            """ AND e."PublishedAt" BETWEEN @since AND @asOf""";
        var duration = options.Duration switch
        {
            SearchDuration.Short => """ AND e."DurationSeconds" < 240""",
            SearchDuration.Medium => """ AND e."DurationSeconds" BETWEEN 240 AND 1200""",
            SearchDuration.Long => """ AND e."DurationSeconds" > 1200""",
            _ => ""
        };
        return Visibility + period + duration;
    }

    private string Order(SearchSort sort)
    {
        const string relevance = "m.tier DESC, m.relevance DESC";
        var media = Type is SearchType.Video or SearchType.Short;
        return sort switch
        {
            SearchSort.Date when media => """e."PublishedAt" DESC NULLS LAST""",
            SearchSort.Views when media => """e."ViewsCount" DESC""",
            SearchSort.Popularity when Type != SearchType.Category => $"{Popularity} DESC, {relevance}",
            _ => $"{relevance}, {Popularity} DESC"
        };
    }

    internal string Build(SearchOptions? settings = null)
    {
        // Russian Snowball can strip the reflexive suffix from short nouns (лося → ло).
        // Keep the final с as a prefix and require the other non-stop words as before.
        var title = $"veyra_search_text({Title})";
        var options = settings ?? new SearchOptions();
        var relevanceFirst = options.Sort == SearchSort.Relevance || Type == SearchType.Category ||
            (Type == SearchType.Channel && options.Sort != SearchSort.Popularity);
        var shortlist = relevanceFirst
            ? "ORDER BY tier DESC, relevance DESC FETCH FIRST @take ROWS WITH TIES" : "";
        var eligible = Filter(options);
        var titlesOnly = options.Scope == SearchScope.Titles;
        var document = titlesOnly ? $"veyra_document({Title}, '')" : $"veyra_document({Title}, {Details})";
        var aliasMatch = titlesOnly ? "false" : AliasMatch;
        // Keep the indexed document as a prefilter in title-only mode.
        var prefilter = titlesOnly ? $"veyra_document({Title}, {Details}) @@ (q.lexical || q.prefix || q.alternate) AND " : "";
        return $"""
            WITH query AS NOT MATERIALIZED (
                SELECT veyra_search_text(@input) AS phrase,
                       (plainto_tsquery('russian', veyra_search_text(@words)) ||
                        CASE WHEN @words ~ '(^| )[а-я][а-я][а-я]?ся$' THEN
                            (plainto_tsquery('russian', regexp_replace(@words, '[а-я]+$', '')) &&
                             to_tsquery('simple', substring(@words from '([а-я]+с)я$') || ':*'))
                        ELSE ''::tsquery END ||
                        plainto_tsquery('english', veyra_search_text(@words))) AS lexical,
                       {PrefixSql} AS prefix,
                       phraseto_tsquery('simple', veyra_search_text(@words)) AS ordered,
                       plainto_tsquery('simple', @alternate) AS alternate
            ), matching_ids AS (
                SELECT e."Id" FROM {Table} e CROSS JOIN query q
                WHERE ({eligible}) AND (
                    {prefilter}{document} @@ (q.lexical || q.prefix || q.alternate) OR ({aliasMatch}))
                {(titlesOnly ? "" : Related)}
            ), matches AS MATERIALIZED (
                SELECT e."Id", CASE
                    WHEN {title} = q.phrase OR ({aliasMatch}) THEN 7
                    WHEN veyra_document({Title}, '') @@ q.ordered THEN 6
                    WHEN veyra_document({Title}, '') @@ q.lexical THEN 5
                    WHEN veyra_document({Title}, '') @@ q.prefix THEN 4
                    WHEN {document} @@ (q.lexical || q.prefix) THEN 3
                    WHEN {document} @@ q.alternate THEN 1
                    ELSE 2 END AS tier,
                    ts_rank_cd({document}, q.lexical || q.prefix || q.alternate, 32) AS relevance
                FROM matching_ids ids JOIN {Table} e ON e."Id" = ids."Id" CROSS JOIN query q
                WHERE ({eligible})
            ), candidates AS (
                SELECT * FROM matches
                UNION ALL
                SELECT e."Id", 0, word_similarity(q.phrase, {title})
                FROM {Table} e CROSS JOIN query q
                WHERE @fuzzy AND (SELECT count(*) FROM matches) < 5
                    AND ({eligible}) AND {title} %> q.phrase
                    AND word_similarity(q.phrase, {title}) >= 0.62
                    AND NOT EXISTS (SELECT 1 FROM matches m WHERE m."Id" = e."Id")
            ), shortlist AS (
                SELECT *, count(*) OVER () AS "Total" FROM candidates
                WHERE NOT EXISTS (SELECT 1 FROM unnest(@seen) issued(id) WHERE issued.id = candidates."Id")
                {shortlist}
            )
            SELECT m."Id", m."Total"
            FROM shortlist m JOIN {Table} e ON e."Id" = m."Id"
            ORDER BY {Order(options.Sort)}, e."Id"
            LIMIT @take
            """;
    }
}
