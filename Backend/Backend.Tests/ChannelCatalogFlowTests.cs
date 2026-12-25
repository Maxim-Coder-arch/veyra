using System.Net;
using System.Text.Json;
using Backend.Application.Helpers;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;
using static Backend.Tests.WatchTestSupport;

namespace Backend.Tests;

public class ChannelCatalogFlowTests
{
    private const string Catalog = "/api/channel/catalog";

    [Fact]
    public async Task Catalog_SearchesChannelNameAndHandleAndPaginatesInStableOrder()
    {
        await using var factory = new AuthApiFactory();
        using var client = CreateClient(factory);
        var first = await RegisterAsync(client, "catalogalphaowner");
        var second = await RegisterAsync(client, "catalogbetaowner");
        await UpdateChannelAsync(client, first.AccessToken, "Северное сияние", "alpha-studio");
        await UpdateChannelAsync(client, second.AccessToken, "Северное море", "beta-studio");

        var firstPage = await GetJsonAsync(client, $"{Catalog}?pageSize=1&search={Uri.EscapeDataString("СЕВЕРНОЕ")}", null);
        Assert.Equal(2, firstPage.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, firstPage.GetProperty("totalPages").GetInt32());
        Assert.Equal("alpha-studio", Assert.Single(Items(firstPage)).GetProperty("slug").GetString());

        var secondPage = await GetJsonAsync(client, $"{Catalog}?page=2&pageSize=1&search={Uri.EscapeDataString("северное")}", null);
        Assert.Equal("beta-studio", Assert.Single(Items(secondPage)).GetProperty("slug").GetString());

        var handle = Assert.Single(Items(await GetJsonAsync(client, $"{Catalog}?search=%40BETA", null)));
        Assert.Equal(await GetChannelIdAsync(client, second.AccessToken), handle.GetProperty("id").GetGuid());
        Assert.False(handle.TryGetProperty("userId", out _));
        Assert.Empty(Items(await GetJsonAsync(client, $"{Catalog}?search=catalogbetaowner", null)));
        Assert.Empty(Items(await GetJsonAsync(client, $"{Catalog}?search=%25", null)));
        Assert.Empty(Items(await GetJsonAsync(client, $"{Catalog}?page=3&pageSize=1", null)));
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"{Catalog}?pageSize=25")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"{Catalog}?page=0")).StatusCode);
    }

    [Fact]
    public async Task Catalog_HidesPrivateAndUndiscoverableChannelsEvenFromOwners()
    {
        await using var factory = new AuthApiFactory();
        using var client = CreateClient(factory);
        var hidden = await RegisterAsync(client, "cataloghiddenowner");
        var privateOwner = await RegisterAsync(client, "catalogprivateowner");
        Assert.Equal(HttpStatusCode.OK, (await SendAuthorizedJsonAsync(client, HttpMethod.Put,
            "/api/users/me/privacy", hidden.AccessToken, new { isDiscoverable = false })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAuthorizedJsonAsync(client, HttpMethod.Put,
            "/api/users/me/privacy", privateOwner.AccessToken, new { isProfilePublic = false })).StatusCode);

        foreach (var token in new[] { null, hidden.AccessToken, privateOwner.AccessToken })
        {
            var page = await GetJsonAsync(client, Catalog, token);
            Assert.Empty(Items(page));
            Assert.Equal(0, page.GetProperty("totalPages").GetInt32());
        }
    }

    [Fact]
    public async Task Catalog_IncludesOnlyFourLatestPublicReadyPublicationsAcrossBothTypes()
    {
        await using var factory = new AuthApiFactory();
        using var client = CreateClient(factory);
        var owner = await RegisterAsync(client, "catalogpublicationowner");
        var emptyOwner = await RegisterAsync(client, "catalogemptyowner");
        var category = await CreateCategoryAsync(factory, "Catalog");
        var now = new DateTime(2026, 12, 18, 12, 0, 0, DateTimeKind.Utc);

        var older = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, category, createdAt: now.AddMinutes(-4));
        var lastShort = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, category,
            createdAt: now.AddMinutes(-3), contentType: VideoContentType.Short);
        var videoTwo = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, category, createdAt: now.AddMinutes(-2));
        var videoOne = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, category, createdAt: now.AddMinutes(-1));
        var firstShort = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, category, createdAt: now,
            contentType: VideoContentType.Short, thumbnailUrl: "https://example.com/preview.jpg");
        await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, category, createdAt: now.AddMinutes(1),
            status: VideoStatus.Processing);
        await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, category, createdAt: now.AddMinutes(2),
            visibility: VideoVisibility.Private);
        await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, category, createdAt: now.AddMinutes(3),
            visibility: VideoVisibility.Unlisted);

        var channelId = await GetChannelIdAsync(client, owner.AccessToken);
        var emptyChannelId = await GetChannelIdAsync(client, emptyOwner.AccessToken);
        var channels = Items(await GetJsonAsync(client, Catalog, owner.AccessToken)).ToArray();
        var previews = channels.Single(item => item.GetProperty("id").GetGuid() == channelId)
            .GetProperty("publications").EnumerateArray().ToArray();
        Assert.Equal(new[] { firstShort, videoOne, videoTwo, lastShort },
            previews.Select(preview => preview.GetProperty("videoId").GetGuid()));
        Assert.Equal(new[] { "Short", "Video", "Video", "Short" },
            previews.Select(preview => preview.GetProperty("contentType").GetString()));
        Assert.DoesNotContain(previews, preview => preview.GetProperty("videoId").GetGuid() == older);
        Assert.Equal("https://example.com/preview.jpg", previews[0].GetProperty("thumbnailUrl").GetString());
        Assert.Equal(120, previews[0].GetProperty("durationSeconds").GetInt32());
        Assert.Empty(channels.Single(item => item.GetProperty("id").GetGuid() == emptyChannelId)
            .GetProperty("publications").EnumerateArray());
    }

    [Theory]
    [InlineData("studio")]
    [InlineData("@studio")]
    public void Catalog_TranslatesSearchAndBoundedPublicationProjectionToPostgres(string term)
    {
        using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql("Host=localhost;Database=translation_only").Options);

        var sql = ChannelHelper.ProjectCatalogPage(ChannelHelper.SearchCatalog(db, term), 2, 8).ToQueryString();

        Assert.Contains("LIMIT", sql);
        Assert.Contains("OFFSET", sql);
        Assert.Contains("ORDER BY", sql);
        Assert.Contains("PublishedAt", sql);
        Assert.Contains("IsDiscoverable", sql);
        Assert.Contains("Visibility", sql);
        Assert.True(sql.Contains("ROW_NUMBER()", StringComparison.OrdinalIgnoreCase) ||
                    sql.Contains("LATERAL", StringComparison.OrdinalIgnoreCase));
    }

    private static JsonElement.ArrayEnumerator Items(JsonElement page) => page.GetProperty("items").EnumerateArray();

    private static async Task UpdateChannelAsync(HttpClient client, string token, string name, string slug) =>
        Assert.Equal(HttpStatusCode.OK, (await SendAuthorizedJsonAsync(client, HttpMethod.Put,
            "/api/channel/me", token, new { name, slug })).StatusCode);
}
