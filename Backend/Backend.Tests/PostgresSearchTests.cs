using Backend.Application.Search;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Backend.Infrastructure.Search;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Backend.Tests;

// Uses the installed search functions and pg_trgm. All catalog rows are local to the SELECT.
public sealed class PostgresSearchTests
{
    private sealed class SearchDatabaseAttribute : FactAttribute
    {
        public SearchDatabaseAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("VEYRA_SEARCH_TEST_CONNECTION")))
                Skip = "Requires a PostgreSQL test database with the search migration already installed.";
        }
    }

    private const string Fixture = """
        WITH "Channels"("Id","Name","Slug","Description","UserId") AS (VALUES
            (md5('channel')::uuid, 'MrBeast', 'beast', 'Creator', 1),
            (md5('hidden')::uuid, 'HiddenStudio', 'hidden', '', 2),
            (md5('private')::uuid, 'PrivateStudio', 'secret', '', 3),
            (md5('visible')::uuid, 'PublicStudio', 'public', '', 4)),
        "UserPrivacySettings"("UserId","IsProfilePublic","IsDiscoverable") AS (VALUES (2,true,false),(3,false,true)),
        "Categories"("Id","Name","Description") AS (VALUES
            (md5('category')::uuid, 'Игры', ''), (md5('unused')::uuid, 'Наука', ''), (md5('privacy')::uuid, 'PrivacyCategory', '')),
        "Sample" AS (
            SELECT md5(key)::uuid AS "Id", title AS "Title", details AS "Description",
                   kind AS "ContentType", visibility AS "Visibility", 0 AS "Status",
                   md5('channel')::uuid AS "ChannelId", 1 AS "AuthorId", md5('category')::uuid AS "CategoryId",
                   now() AS "CreatedAt", now() AS "PublishedAt", views AS "ViewsCount"
            FROM (VALUES
                ('guardians','Стражи Галактики: Праздничный спецвыпуск (2022) | Дубляж Red Head Sound','',0,0,1),
                ('exact','Minecraft','',0,0,1),
                ('partial','Minecraft gameplay','',0,0,500000),
                ('details','Gameplay','Minecraft',0,0,5000000),
                ('redstone','Minecraft redstone','',0,0,1),
                ('private','Minecraft','',0,2,9000000),
                ('short','Minecraft','',1,0,5),
                ('ru','Майнкрафт выживание','',0,0,1),
                ('layout','Привет','',0,0,1),
                ('typo','Машина времени','',0,0,1),
                ('prefix','Программирование','',0,0,1),
                ('code','C#','',0,0,1),
                ('web','ASP.NET','',0,0,1),
                ('node','Node.js','',0,0,1),
                ('ordered','Discover new worlds today','',0,0,1),
                ('reversed','Worlds new','',0,0,500000),
                ('other','C++','',0,0,1),
                ('animal','Лес','Видео о лосях',0,0,1),
                ('english','Running dogs','',0,0,1)
            ) AS sample(key,title,details,kind,visibility,views)
            UNION ALL
            SELECT md5(label)::uuid, 'PrivacyTitle', '', 0, visibility, status,
                   md5(channel)::uuid, owner_id, md5('privacy')::uuid, now(), now(), 0
            FROM (VALUES
                ('allowed','visible',4,0,0),
                ('hidden-owner','hidden',2,0,0),
                ('private-owner','private',3,0,0),
                ('draft','visible',4,0,2),
                ('unlisted','visible',4,1,0),
                ('restricted','visible',4,2,0)
            ) privacy(label,channel,owner_id,visibility,status)
        ),
        "Videos" AS (
            SELECT *, NULL::integer AS "DurationSeconds" FROM "Sample"
            UNION ALL
            SELECT md5('clip' || i)::uuid, 'Boundary', '', kind, 0, 0,
                   md5('channel')::uuid, 1, md5('category')::uuid, now(),
                   timestamptz '2026-01-01 00:00:00Z' - age_hours * interval '1 hour', views, seconds
            FROM (VALUES (1,0,1,239,2),(2,0,24,240,10),(3,0,168,1200,5),(4,0,720,1201,4),
                         (5,0,8760,NULL,1),(6,0,8761,1201,3),(7,1,24,239,4),(8,1,24,239,4))
                clips(i,kind,age_hours,seconds,views)
        ),
        "ChannelSubscriptions" AS (SELECT null::uuid AS "ChannelId" WHERE false),
        "VideoReactions" AS (SELECT null::uuid AS "VideoId", true AS "IsLike" WHERE false),
        "Comments" AS (SELECT null::uuid AS "VideoId", false AS "IsDeleted" WHERE false),
        "VideoStatsHourly" AS (SELECT null::uuid AS "VideoId", 0 AS "TotalViewsCount", now() AS "HourStart" WHERE false),
        "VideoViews" AS (SELECT null::uuid AS "VideoId", 1 AS "UserId", 1 AS "AnonymousViewerId", now() AS "ViewedAt" WHERE false
            UNION ALL SELECT md5('clip8')::uuid, 8, NULL, now() FROM generate_series(1,4))
        """;

    [SearchDatabase]
    public async Task Cyrillic_movie_title_matches_automatic_search_regardless_of_capitalization()
    {
        await using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(Environment.GetEnvironmentVariable("VEYRA_SEARCH_TEST_CONNECTION")).Options);
        var source = SearchSources.Publications(VideoContentType.Video);
        var options = new SearchOptions { Cycles = 2 };
        var sql = Fixture + " SELECT hits.* FROM (" + source.Build(options) + ") hits";
        var id = await db.Database.SqlQueryRaw<Guid>("""SELECT md5('guardians')::uuid AS "Value" """).SingleAsync();
        foreach (var text in new[] { "Стражи галактики", "СТРАЖИ ГАЛАКТИКИ", "стражи галак" })
        {
            var query = SearchNormalizer.Normalize(text)!;
            var parameters = SearchSql.Parameters(query, options.Size(SearchType.Video, 10) + 1);
            Assert.Equal(id, Assert.Single(await db.Database.SqlQueryRaw<SearchHit>(sql, parameters).ToListAsync()).Id);
            Assert.StartsWith("Стражи Галактики:", Assert.Single(await Titles(query)));
        }

        Assert.Single(await Titles(SearchNormalizer.Normalize("PrivacyTitle")!));
        Assert.Empty(await Titles(SearchNormalizer.Normalize("PrivacyCategory")!));

        Task<List<string>> Titles(SearchQuery query) =>
            db.Database.SqlQueryRaw<string>(Fixture + " " + PostgresSearchTitles.Sql,
                PostgresSearchTitles.Parameters(query)).ToListAsync();

    }

    [SearchDatabase]
    public async Task Ranks_public_results_and_handles_language_variants()
    {
        await using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(Environment.GetEnvironmentVariable("VEYRA_SEARCH_TEST_CONNECTION")).Options);
        var videos = SearchSources.Publications(VideoContentType.Video);

        async Task<List<SearchHit>> Check(SearchSql source, string input, string expected)
        {
            var sql = Fixture + " SELECT hits.* FROM (" + source.Build() + ") hits";
            var query = SearchNormalizer.Normalize(input)!;
            var parameters = SearchSql.Parameters(query, 10);
            var results = await db.Database.SqlQueryRaw<SearchHit>(sql, parameters).ToListAsync();
            var id = await db.Database.SqlQuery<Guid>($"SELECT md5({expected})::uuid AS \"Value\"").SingleAsync();
            if (expected.Length == 0) Assert.Empty(results);
            else Assert.Equal(id, results.First().Id);
            return results;
        }

        foreach (var term in new[] { "PrivacyTitle", "PrivacyCategory", "PublicStudio" })
            Assert.Single(await Check(videos, term, "allowed"));
        await Check(videos, "PrivateStudio", "");
        await Check(videos, "HiddenStudio", "");
        var first = await Check(videos, "Minecraft", "exact");
        Assert.Equal(4, first.Count);
        var descriptionHit = await db.Database.SqlQueryRaw<Guid>("""SELECT md5('details')::uuid AS "Value" """).SingleAsync();
        Assert.Equal(descriptionHit, first.Last().Id);
        Assert.Equal(first, await Check(videos, "Minecraft", "exact"));
        await Check(videos, "Minecraft redstone", "redstone");
        await Check(videos, "майнкрафт", "ru");
        await Check(videos, "майнкрафт выживание", "ru");
        await Check(videos, "ghbdtn", "layout");
        await Check(videos, "Машина времини", "typo");
        await Check(videos, "программир", "prefix");
        Assert.Single(await Check(videos, "C#", "code"));
        await Check(videos, "видео про лося", "animal");
        await Check(videos, "run dog", "english");
        await Check(videos, "new worlds", "ordered");
        await Check(videos, "ASP.NET", "web");
        await Check(videos, "Node.js", "node");
        await Check(videos, "C++", "other");
        await Check(videos, "несуществующий123", "");
        Assert.Single(await Check(SearchSources.Publications(VideoContentType.Short), "Minecraft", "short"));
        Assert.Single(await Check(SearchSources.Channels, "MrBeast", "channel"));
        await Check(SearchSources.Categories, "Наука", "unused");
    }

    [SearchDatabase]
    public async Task Filters_before_counting_and_pages_remaining_ids_in_each_order()
    {
        await using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(Environment.GetEnvironmentVariable("VEYRA_SEARCH_TEST_CONNECTION")).Options);
        var video = SearchSources.Publications(VideoContentType.Video);
        var shorts = SearchSources.Publications(VideoContentType.Short);
        var at = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        async Task<List<SearchHit>> Run(SearchOptions options, SearchSql? source = null,
            string text = "Boundary", int size = 10, Guid[]? seen = null, string fixture = Fixture)
        {
            var query = SearchNormalizer.Normalize(text)! with { Options = options, AsOf = at };
            var sql = fixture + " SELECT hits.* FROM (" + (source ?? video).Build(options) + ") hits";
            return await db.Database.SqlQueryRaw<SearchHit>(sql, SearchSql.Parameters(query, size, seen)).ToListAsync();
        }

        foreach (var period in Enum.GetValues<SearchPeriod>())
        {
            var rows = await Run(new() { Period = period });
            Assert.Equal(period == SearchPeriod.All ? 6 : (int)period, rows.Count);
            Assert.All(rows, row => Assert.Equal(rows.Count, row.Total));
        }
        foreach (var (duration, count) in new[] { (SearchDuration.Short, 1), (SearchDuration.Medium, 2), (SearchDuration.Long, 2) })
            Assert.Equal(count, (await Run(new() { Duration = duration })).Count);

        var strict = new SearchOptions { Scope = SearchScope.Titles, Duration = SearchDuration.Short, Period = SearchPeriod.Week };
        Assert.Equal(2, (await Run(strict, shorts)).Count);
        Assert.Single(await Run(strict, SearchSources.Channels, "MrBeast"));
        Assert.Single(await Run(strict, SearchSources.Categories, "Наука"));
        Assert.Empty(await Run(new() { Scope = SearchScope.Titles }, video, "PublicStudio"));
        Assert.Equal(3, (await Run(new() { Scope = SearchScope.Titles }, video, "Minecraft")).Count);
        var newest = (await Run(new() { Period = SearchPeriod.Hour })).Single();
        Assert.Equal(newest.Id, (await Run(new() { Sort = SearchSort.Date })).First().Id);
        Assert.Equal((await Run(new() { Duration = SearchDuration.Medium, Sort = SearchSort.Date })).First().Id,
            (await Run(new() { Sort = SearchSort.Views })).First().Id);
        var repeated = await db.Database.SqlQueryRaw<Guid>("""SELECT md5('clip8')::uuid AS "Value" """).SingleAsync();
        Assert.Equal(repeated, (await Run(new() { Sort = SearchSort.Popularity }, shorts)).First().Id);

        // An unread hit overtakes the previous page. Offset or last-score paging would skip it.
        var promoted = Fixture.Replace("(5,0,8760,NULL,1)", "(5,0,8760,NULL,100000)");
        foreach (var sort in new[] { SearchSort.Views, SearchSort.Popularity })
        {
            var options = new SearchOptions { Sort = sort };
            var before = await Run(options);
            var first = before.Take(2).Select(hit => hit.Id).ToArray();
            var rest = await Run(options, seen: first, fixture: promoted);
            Assert.Equal(before.Last().Id, rest.First().Id);
            Assert.Equal(before.Count, first.Concat(rest.Select(hit => hit.Id)).Distinct().Count());
        }

        foreach (var sort in Enum.GetValues<SearchSort>())
        {
            var settings = new SearchOptions { Sort = sort };
            Assert.Single(await Run(settings, SearchSources.Channels, "MrBeast"));
            Assert.Single(await Run(settings, SearchSources.Categories, "Наука"));
            var ordered = (await Run(settings)).Select(hit => hit.Id).ToArray();
            var seen = new List<Guid>();
            for (var i = 0; i < 3; i++)
                seen.AddRange((await Run(settings, size: 2, seen: seen.ToArray())).Select(hit => hit.Id));
            Assert.Equal(ordered, seen);
            Assert.Empty(await Run(settings, seen: seen.ToArray()));
            Assert.Single(await Run(settings, video, "PrivacyCategory"));
            Assert.Empty(await Run(settings, video, "HiddenStudio"));
        }
    }
}
