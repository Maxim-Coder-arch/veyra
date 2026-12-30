using Backend.Domain.Enums;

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
                 WHERE v."ChannelId" = e."Id" AND v."Status" = 0 AND v."Visibility" = 0
                   AND coalesce(v."PublishedAt", v."CreatedAt") >= now() - interval '30 days'
                 ORDER BY coalesce(v."PublishedAt", v."CreatedAt") DESC, v."Id" LIMIT 5) recent)
        """,
        AliasMatch: """lower(e."Slug") = lower(@input)""");
}
