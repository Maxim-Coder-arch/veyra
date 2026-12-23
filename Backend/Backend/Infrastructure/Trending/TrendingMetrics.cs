using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Trending;

internal sealed class TrendingMetrics(ApplicationDbContext db)
{
    // One scan over the largest ready window. Expand into ready periods in SQL,
    // group known viewer keys before capping, and transfer only per-video totals.
    internal Task<List<PublicationMetrics>> PublicationsAsync(
        DateTime asOfUtc, int[] hours, CancellationToken cancellationToken) =>
        db.Database.SqlQuery<PublicationMetrics>($"""
            WITH periods AS (
                SELECT h AS hours, {asOfUtc} - h * INTERVAL '1 hour' AS current_start,
                    {asOfUtc} - (2 * h) * INTERVAL '1 hour' AS previous_start
                FROM unnest({hours}) AS h
            ), viewer_buckets AS (
                SELECT p.hours, v."Id" AS video_id,
                    w."QualifiedAt" >= p.current_start AS is_current,
                    COALESCE(w."UserId", w."AnonymousViewerId") AS viewer_id,
                    w."UserId" IS NOT NULL AS is_account,
                    count(*) AS raw_views,
                    count(w."SessionId") AS session_rows,
                    count(DISTINCT w."SessionId") FILTER (
                        WHERE v."ContentType" = {(int)VideoContentType.Short}
                          AND w."QualifiedAt" >= p.current_start
                          AND (w."UserId" IS NOT NULL OR w."AnonymousViewerId" IS NOT NULL)
                    ) AS distinct_sessions
                FROM "VideoViews" w
                JOIN "Videos" v ON v."Id" = w."VideoId"
                JOIN "Channels" ch ON ch."Id" = v."ChannelId"
                JOIN "User" author_account ON author_account."Id" = v."AuthorId"
                JOIN "User" owner_account ON owner_account."Id" = ch."UserId"
                LEFT JOIN "UserPrivacySettings" author ON author."UserId" = v."AuthorId"
                LEFT JOIN "UserPrivacySettings" owner ON owner."UserId" = ch."UserId"
                JOIN periods p ON w."QualifiedAt" >= p.previous_start
                WHERE w."IsQualified" AND w."QualifiedAt" IS NOT NULL
                  AND w."QualifiedAt" >= {asOfUtc.AddHours(-2 * hours.Max())}
                  AND w."QualifiedAt" < {asOfUtc}
                  AND w."UserId" IS DISTINCT FROM v."AuthorId"
                  AND v."Status" = {(int)VideoStatus.Ready}
                  AND v."Visibility" = {(int)VideoVisibility.Public}
                  AND COALESCE(v."PublishedAt", v."CreatedAt") <= {asOfUtc}
                  AND author_account."Status" = {(int)UserStatus.Active}
                  AND owner_account."Status" = {(int)UserStatus.Active}
                  AND author."IsProfilePublic" IS DISTINCT FROM FALSE
                  AND owner."IsProfilePublic" IS DISTINCT FROM FALSE
                  AND author."IsDiscoverable" IS DISTINCT FROM FALSE
                  AND owner."IsDiscoverable" IS DISTINCT FROM FALSE
                GROUP BY p.hours, video_id, is_current, viewer_id, is_account
            ), video_totals AS (
                SELECT hours, video_id,
                    COALESCE(sum(CASE WHEN viewer_id IS NULL THEN raw_views ELSE least(raw_views, 3) END)
                        FILTER (WHERE is_current), 0)::bigint AS current_views,
                    COALESCE(sum(CASE WHEN viewer_id IS NULL THEN raw_views ELSE least(raw_views, 3) END)
                        FILTER (WHERE NOT is_current), 0)::bigint AS previous_views,
                    COALESCE(sum(raw_views) FILTER (WHERE is_current), 0)::bigint AS raw_current,
                    COALESCE(sum(session_rows) FILTER (
                        WHERE is_current AND distinct_sessions > 0), 0)::bigint AS identified_sessions,
                    count(*) FILTER (WHERE is_current AND distinct_sessions > 0) AS viewers,
                    count(*) FILTER (WHERE is_current AND distinct_sessions >= 2) AS repeat_viewers
                FROM viewer_buckets
                GROUP BY hours, video_id
            ), discussions AS (
                SELECT totals.hours, totals.video_id, count(DISTINCT c."AuthorId") AS commenters
                FROM "Comments" c
                JOIN video_totals totals ON totals.video_id = c."VideoId" AND totals.current_views > 0
                JOIN periods p ON p.hours = totals.hours AND c."CreatedAt" >= p.current_start
                JOIN "Videos" v ON v."Id" = totals.video_id AND c."AuthorId" <> v."AuthorId"
                WHERE NOT c."IsDeleted" AND c."CreatedAt" < {asOfUtc}
                  AND c."CreatedAt" >= {asOfUtc.AddHours(-hours.Max())}
                GROUP BY totals.hours, totals.video_id
            )
            SELECT totals.hours AS "PeriodHours", v."Id" AS "VideoId", v."ChannelId", v."CategoryId",
                v."ContentType" AS "ContentType",
                owner."IsDiscoverable" IS DISTINCT FROM FALSE AS "ChannelDiscoverable",
                totals.current_views AS "CurrentViews", totals.previous_views AS "PreviousViews",
                totals.raw_current AS "RawCurrentViews", totals.identified_sessions AS "IdentifiedSessions",
                totals.viewers AS "KnownViewers", totals.repeat_viewers AS "RepeatViewers",
                COALESCE(discussions.commenters, 0) AS "Commenters"
            FROM video_totals totals
            JOIN "Videos" v ON v."Id" = totals.video_id
            JOIN "Channels" ch ON ch."Id" = v."ChannelId"
            LEFT JOIN "UserPrivacySettings" owner ON owner."UserId" = ch."UserId"
            LEFT JOIN discussions ON discussions.hours = totals.hours AND discussions.video_id = totals.video_id
            """).ToListAsync(cancellationToken);

    // All reads run in the same PostgreSQL transaction snapshot. If events at/after T
    // are already visible, reverse their net effect to recover active subscriptions at T.
    internal Task<List<SubscriberMetrics>> SubscribersAsync(
        DateTime asOfUtc, int[] hours, Guid[] viewedChannels, CancellationToken cancellationToken) =>
        db.Database.SqlQuery<SubscriberMetrics>($"""
            WITH periods AS (
                SELECT h AS hours, {asOfUtc} - h * INTERVAL '1 hour' AS window_start
                FROM unnest({hours}) AS h
            ), events AS (
                SELECT e."ChannelId", e."CreatedAt",
                    CASE WHEN e."EventType" = {(int)ChannelSubscriptionEventType.Subscribe} THEN 1 ELSE -1 END AS delta
                FROM "ChannelSubscriptionEvents" e
                WHERE e."CreatedAt" >= {asOfUtc.AddHours(-hours.Max())}
            ), changes AS (
                SELECT events."ChannelId", p.hours,
                    sum(events.delta) FILTER (WHERE events."CreatedAt" < {asOfUtc}) AS net,
                    sum(events.delta) FILTER (WHERE events."CreatedAt" >= {asOfUtc}) AS after_as_of
                FROM events
                JOIN periods p ON events."CreatedAt" >= p.window_start
                GROUP BY events."ChannelId", p.hours
            ), candidate_channels AS (
                SELECT changes."ChannelId" FROM changes WHERE changes.net > 0
                UNION
                SELECT unnest({viewedChannels})
            ), eligible_channels AS (
                SELECT ch."Id"
                FROM candidate_channels c
                JOIN "Channels" ch ON ch."Id" = c."ChannelId"
                JOIN "User" owner_account ON owner_account."Id" = ch."UserId"
                LEFT JOIN "UserPrivacySettings" owner ON owner."UserId" = ch."UserId"
                WHERE owner_account."Status" = {(int)UserStatus.Active}
                  AND owner."IsProfilePublic" IS DISTINCT FROM FALSE
                  AND owner."IsDiscoverable" IS DISTINCT FROM FALSE
                  AND EXISTS (
                      SELECT 1 FROM "Videos" v
                      JOIN "User" author_account ON author_account."Id" = v."AuthorId"
                      LEFT JOIN "UserPrivacySettings" author ON author."UserId" = v."AuthorId"
                      WHERE v."ChannelId" = ch."Id"
                        AND v."Status" = {(int)VideoStatus.Ready}
                        AND v."Visibility" = {(int)VideoVisibility.Public}
                        AND COALESCE(v."PublishedAt", v."CreatedAt") <= {asOfUtc}
                        AND author_account."Status" = {(int)UserStatus.Active}
                        AND author."IsProfilePublic" IS DISTINCT FROM FALSE
                  )
            ), active_counts AS (
                SELECT c."Id", count(s."ChannelId") AS active
                FROM eligible_channels c
                LEFT JOIN "ChannelSubscriptions" s ON s."ChannelId" = c."Id"
                GROUP BY c."Id"
            )
            SELECT p.hours AS "PeriodHours", active_counts."Id" AS "ChannelId",
                COALESCE(changes.net, 0) AS "NetSubscribers",
                active_counts.active - COALESCE(changes.after_as_of, 0) AS "ActiveSubscribers"
            FROM active_counts
            CROSS JOIN periods p
            LEFT JOIN changes ON changes."ChannelId" = active_counts."Id" AND changes.hours = p.hours
            """).ToListAsync(cancellationToken);
}

internal sealed record PublicationMetrics(
    int PeriodHours, Guid VideoId, Guid ChannelId, Guid CategoryId, int ContentType, bool ChannelDiscoverable,
    long CurrentViews, long PreviousViews, long RawCurrentViews, long IdentifiedSessions,
    long KnownViewers, long RepeatViewers, long Commenters);

internal sealed record SubscriberMetrics(int PeriodHours, Guid ChannelId, long NetSubscribers, long ActiveSubscribers);
