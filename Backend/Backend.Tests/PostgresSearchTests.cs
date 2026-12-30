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
        "Videos" AS (
            SELECT md5(key)::uuid AS "Id", title AS "Title", details AS "Description",
                   kind AS "ContentType", visibility AS "Visibility", 0 AS "Status",
                   md5('channel')::uuid AS "ChannelId", 1 AS "AuthorId", md5('category')::uuid AS "CategoryId",
                   now() AS "CreatedAt", now() AS "PublishedAt", views AS "ViewsCount"
            FROM (VALUES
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
        "ChannelSubscriptions" AS (SELECT null::uuid AS "ChannelId" WHERE false),
        "VideoReactions" AS (SELECT null::uuid AS "VideoId", true AS "IsLike" WHERE false),
        "Comments" AS (SELECT null::uuid AS "VideoId", false AS "IsDeleted" WHERE false),
        "VideoStatsHourly" AS (SELECT null::uuid AS "VideoId", 0 AS "TotalViewsCount", now() AS "HourStart" WHERE false),
        "VideoViews" AS (SELECT null::uuid AS "VideoId", 1 AS "UserId", 1 AS "AnonymousViewerId", now() AS "ViewedAt" WHERE false)
        """;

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
}
