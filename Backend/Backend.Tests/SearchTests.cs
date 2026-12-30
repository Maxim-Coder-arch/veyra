using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Backend.Application.Search;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Xunit;

namespace Backend.Tests;

public class SearchTests
{
    [Theory]
    [InlineData("  C# ", "c#")]
    [InlineData("C++", "c++")]
    [InlineData("Node.js", "node.js")]
    [InlineData("ASP.NET", "asp.net")]
    [InlineData("ЁЛКА", "елка")]
    public void Normalizes_without_losing_technical_terms(string input, string expected)
    {
        var query = SearchNormalizer.Normalize(input)!;
        Assert.Equal(expected, Assert.Single(query.Terms));
        Assert.Null(query.Alternate);
    }

    [Theory]
    [InlineData("ghbdtn", "привет")]
    [InlineData("руддщ", "hello")]
    [InlineData("привет hello", null)]
    [InlineData("HTTP", null)]
    [InlineData("AI", null)]
    public void Layout_does_not_replace_original(string input, string? alternate)
    {
        var query = SearchNormalizer.Normalize(input)!;
        Assert.Equal(input.ToLowerInvariant(), query.Text);
        Assert.Equal(alternate, query.Alternate);
    }

    [Fact]
    public async Task Empty_input_and_invalid_parameters_do_not_require_postgres()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();
        var result = await client.GetFromJsonAsync<JsonElement>("/api/search?q=%20%26%21");
        Assert.Equal(0, result.GetProperty("total").GetInt64());
        foreach (var query in new[] { "cursor=invalid", "scope=tags", "sort=unknown", "duration=99", "period=0day", "cycles=0", "cycles=6", "types=User", "types=0", "types=99", "limit=0", "limit=41", "q=" + new string('a', 161) })
        {
            using var response = await client.GetAsync("/api/search?" + query);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
    }

    [Fact]
    public void Search_migration_generates_indexes_without_connecting_to_a_database()
    {
        using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql("Host=localhost;Database=unused").Options);
        var script = db.GetService<IMigrator>().GenerateScript("20261226113615_ScopeHomeFeedSessionsToCategory");
        Assert.Contains("CREATE EXTENSION IF NOT EXISTS pg_trgm", script);
        Assert.Equal(6, script.Split("USING gin").Length - 1);
    }

    [Fact]
    public void Card_batches_translate_to_one_bounded_query_per_type()
    {
        using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql("Host=localhost;Database=unused").Options);
        var ids = new[] { Guid.NewGuid(), Guid.NewGuid() };
        foreach (var sql in new[] { Infrastructure.Search.PostgresSearchProvider.ChannelCards(db, ids).ToQueryString(),
                     Infrastructure.Search.PostgresSearchProvider.CategoryCards(db, ids).ToQueryString() })
        {
            Assert.Contains("IsDiscoverable", sql);
            Assert.Contains("IsProfilePublic", sql);
            Assert.True(sql.Contains("LIMIT 4") || sql.Contains("<= 4"), sql);
        }
    }
}
