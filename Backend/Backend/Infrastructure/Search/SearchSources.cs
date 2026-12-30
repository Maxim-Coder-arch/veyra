using Backend.Domain.Enums;
using Backend.Application.Search;

namespace Backend.Infrastructure.Search;

internal static class SearchSources
{
    private static string Discoverable(string owner) => $"""
        NOT EXISTS (SELECT 1 FROM "UserPrivacySettings" p
                    WHERE p."UserId" = {owner} AND (NOT p."IsProfilePublic" OR NOT p."IsDiscoverable"))
        """;

    public static readonly SearchSql Categories = new(
        "\"Categories\"", "e.\"Name\"", "e.\"Description\"", "true", "NULL::integer");

    public static readonly SearchSql Channels = new(
        "\"Channels\"", "e.\"Name\"", """e."Slug" || ' ' || coalesce(e."Description", '')""",
        Discoverable("e.\"UserId\""),
        """
        ln(1 + (SELECT count(*) FROM "ChannelSubscriptions" s WHERE s."ChannelId" = e."Id"))
        + (SELECT coalesce(sum(1 + ln(1 + recent."ViewsCount"::float8)
                + ln(1 + (SELECT count(*) FROM "VideoReactions" r
                          WHERE r."VideoId" = recent."Id" AND r."IsLike"))), 0) / 5
           FROM (SELECT v."Id", v."ViewsCount" FROM "Videos" v
                 WHERE v."ChannelId" = e."Id" AND v."AuthorId" = e."UserId" AND v."Status" = 0 AND v."Visibility" = 0
                   AND coalesce(v."PublishedAt", v."CreatedAt") >= @asOf - interval '30 days'
                 ORDER BY coalesce(v."PublishedAt", v."CreatedAt") DESC, v."Id" LIMIT 5) recent)
        """,
        Type: SearchType.Channel, AliasMatch: """e."Slug" = @input""");

    private static string VisiblePublication(string alias, VideoContentType type) =>
        $"""{alias}."ContentType" = {(int)type} AND {PublicReady(alias)}""";

    internal static string PublicReady(string alias) =>
        $"""
        {alias}."Status" = {(int)VideoStatus.Ready} AND {alias}."Visibility" = {(int)VideoVisibility.Public}
        AND {Discoverable($"{alias}.\"AuthorId\"")}
        AND EXISTS (SELECT 1 FROM "Channels" c WHERE c."Id" = {alias}."ChannelId"
                    AND c."UserId" = {alias}."AuthorId")
        """;

    public static SearchSql Publications(VideoContentType type) => new(
        "\"Videos\"", "e.\"Title\"", "e.\"Description\"",
        VisiblePublication("e", type),
        Popularity: VideoSignals + (type == VideoContentType.Short ? RepeatSignal : ""),
        Type: type == VideoContentType.Short ? SearchType.Short : SearchType.Video,
        Related: $"""
        UNION
        SELECT v."Id" FROM "Channels" c JOIN "Videos" v ON v."ChannelId" = c."Id" CROSS JOIN query q
        WHERE {VisiblePublication("v", type)}
          AND veyra_document(c."Name", c."Slug" || ' ' || coalesce(c."Description", '')) @@ (q.lexical || q.prefix)
        UNION
        SELECT v."Id" FROM "Categories" k JOIN "Videos" v ON v."CategoryId" = k."Id" CROSS JOIN query q
        WHERE {VisiblePublication("v", type)}
          AND veyra_document(k."Name", k."Description") @@ (q.lexical || q.prefix)
        """);

    private const string VideoSignals = """
        ln(1 + e."ViewsCount"::float8)
        + ln(1 + (SELECT count(*) FROM "VideoReactions" r WHERE r."VideoId" = e."Id" AND r."IsLike"))
        + ln(1 + (SELECT count(*) FROM "Comments" c WHERE c."VideoId" = e."Id" AND NOT c."IsDeleted"))
        + ln(1 + (SELECT coalesce(sum(h."TotalViewsCount"), 0) FROM "VideoStatsHourly" h
                  WHERE h."VideoId" = e."Id" AND h."HourStart" >= date_trunc('hour', @asOf) - interval '23 hours'))
        + CASE WHEN coalesce(e."PublishedAt", e."CreatedAt") >= @asOf - interval '7 days' THEN 1 ELSE 0 END
        """;

    private const string RepeatSignal = """
        + ln(1 + (SELECT coalesce(sum(least(repeats.n - 1, 3)), 0)
                  FROM (SELECT count(*) AS n FROM "VideoViews" v
                        WHERE v."VideoId" = e."Id" AND v."ViewedAt" >= @asOf - interval '24 hours'
                          AND (v."UserId" IS NOT NULL OR v."AnonymousViewerId" IS NOT NULL)
                        GROUP BY v."UserId", v."AnonymousViewerId") repeats))
        """;
}
