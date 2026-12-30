using System.Net;
using Backend.Application.Search;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Backend.Tests;

public class SearchActivityTests
{
    private sealed class Capture : ISearchProvider, ISearchTitles, ISearchStatistics, ISearchHistoryStore
    {
        public List<(Guid User, string Original, string Normalized)> Writes { get; } = [];
        public List<(string Text, bool IsPublic)> Statistics { get; } = [];
        public List<string> Titles { get; } = [];
        public Task<IReadOnlyList<string>> FindAsync(SearchQuery query, CancellationToken token) =>
            Task.FromResult<IReadOnlyList<string>>(Titles);
        public bool More { get; set; }
        public bool FailHistory { get; set; }
        public List<HistoryItem> Recent { get; } = [];
        public List<string> Popular { get; } = [];

        public Task<SearchResponse> SearchAsync(SearchQuery query, IReadOnlySet<SearchType> types,
            int limit, CancellationToken token) => Task.FromResult(new SearchResponse
            {
                Categories = new(1, [new SearchCategory { Name = "Minecraft" }], More)
            });

        public Task SaveAsync(Guid userId, string original, string normalized, CancellationToken token)
        {
            if (FailHistory) throw new TimeoutException();
            Writes.Add((userId, original, normalized));
            return Task.CompletedTask;
        }

        public Task IncrementAsync(string normalized, bool isPublic, CancellationToken token)
        {
            Statistics.Add((normalized, isPublic));
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<HistoryItem>> ReadAsync(Guid userId, CancellationToken token) =>
            Task.FromResult<IReadOnlyList<HistoryItem>>(Recent);

        public Task<IReadOnlyList<string>> PopularAsync(string prefix, int limit, CancellationToken token) =>
            Task.FromResult<IReadOnlyList<string>>(Popular.Where(text => text.StartsWith(prefix, StringComparison.Ordinal))
                .Take(limit).ToArray());

        public Task<int> DeleteAsync(Guid userId, Guid? id, CancellationToken token) => throw new NotSupportedException();
    }

    [Fact]
    public void Cycles_preserve_independent_lane_sizes_and_legacy_limits()
    {
        var web = new SearchOptions { Cycles = 2 };
        Assert.Equal(6, web.Size(SearchType.Video, 10));
        Assert.Equal(14, web.Size(SearchType.Short, 10));
        Assert.Equal(4, web.Size(SearchType.Category, 10));
        Assert.Equal(2, web.Size(SearchType.Channel, 10));
        foreach (var type in Enum.GetValues<SearchType>()) Assert.Equal(17, new SearchOptions().Size(type, 17));
    }

    [Fact]
    public async Task Records_only_executed_searches_and_preserves_results_on_write_failure()
    {
        var capture = new Capture();
        using var continuations = new SearchContinuations();
        var service = new SearchService(capture,
            new SearchActivity(capture, capture, NullLogger<SearchActivity>.Instance), continuations);
        var user = Guid.NewGuid();
        await service.SearchAsync("   ", null, 10, default, user);
        await service.SearchAsync("invalid", ["User"], 10, default, user);
        await service.SearchAsync("invalid", null, 41, default, user);
        Assert.Empty(capture.Statistics);
        Assert.Empty(capture.Writes);

        await service.SearchAsync("  MineCraft  ", null, 10, default, user);
        await service.SearchAsync("guest@example.org", null, 10, default);
        Assert.Equal((user, "  MineCraft  ", "minecraft"), Assert.Single(capture.Writes));
        Assert.Equal(("minecraft", true), capture.Statistics[0]);
        Assert.False(capture.Statistics[1].IsPublic);

        capture.FailHistory = true;
        var result = await service.SearchAsync("Minecraft", null, 10, default, user);
        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.Data!.Total);
        Assert.Equal(3, capture.Statistics.Count);
    }

    [Fact]
    public async Task Suggestions_prioritize_original_history_and_do_not_record_input()
    {
        var capture = new Capture();
        var service = new SearchSuggestions(capture, capture, capture, NullLogger<SearchSuggestions>.Instance);
        capture.Recent.Add(new(Guid.NewGuid(), "Ёлка", DateTime.UtcNow));
        capture.Recent.Add(new(Guid.NewGuid(), "Игры", DateTime.UtcNow));
        capture.Popular.Add("елка");
        capture.Popular.AddRange(Enumerable.Range(1, 15).Select(i => $"елка {i}"));

        var user = Guid.NewGuid();
        var items = (await service.GetAsync(user, " ЕЛ ", default)).Data!;
        Assert.Equal(10, items.Count);
        Assert.Equal("Ёлка", items[0].Query);
        Assert.Equal(capture.Recent[0].Id, items[0].HistoryId);
        Assert.Equal("елка 1", items[1].Query);
        var guest = (await service.GetAsync(null, "ёл", default)).Data!;
        Assert.All(guest, item => Assert.Equal("popular", item.Source));
        Assert.Empty((await service.GetAsync(user, "", default)).Data!);
        Assert.Empty((await service.GetAsync(user, "е", default)).Data!);
        capture.Titles.AddRange(["Стражи Галактики", "стражи галактики"]);
        var title = Assert.Single((await service.GetAsync(null, "стражи", default)).Data!);
        Assert.Equal("title", title.Source);
        Assert.Equal("Стражи Галактики", title.Query);
        Assert.Empty(capture.Writes);
        Assert.Empty(capture.Statistics);
    }

    [Fact]
    public async Task Guests_cannot_read_or_delete_account_history()
    {
        await using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/search/history")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.DeleteAsync("/api/search/history")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.DeleteAsync($"/api/search/history/{Guid.NewGuid()}")).StatusCode);
    }

    [Fact]
    public async Task Continuations_bind_the_execution_and_never_repeat_activity()
    {
        using var store = new SearchContinuations();
        var capture = new Capture { More = true };
        var service = new SearchService(capture,
            new SearchActivity(capture, capture, NullLogger<SearchActivity>.Instance), store);
        var viewer = Guid.NewGuid();
        var settings = new SearchOptions { Scope = SearchScope.Titles, Cycles = 2 };
        var first = await service.SearchAsync("Minecraft", ["Category", "Video"], 10, default, viewer, settings);
        var cursor = Assert.IsType<string>(first.Data!.NextCursor);
        capture.More = false;
        foreach (var other in new[] { settings with { Scope = SearchScope.All }, settings with { Sort = SearchSort.Date },
                     settings with { Period = SearchPeriod.Hour }, settings with { Duration = SearchDuration.Long },
                     settings with { Cycles = 1 } })
            Assert.False((await service.SearchAsync("Minecraft", ["Video", "Category"], 10, default, viewer, other, cursor)).IsSuccess);
        Assert.False((await service.SearchAsync("Minecraft", ["Category"], 10, default, viewer, settings, cursor)).IsSuccess);
        Assert.False((await service.SearchAsync("Other", ["Video", "Category"], 10, default, viewer, settings, cursor)).IsSuccess);
        Assert.False((await service.SearchAsync("Minecraft", ["Video", "Category"], 10, default, null, settings, cursor)).IsSuccess);
        var last = await service.SearchAsync("Minecraft", ["Video", "Category"], 10, default, viewer, settings, cursor);
        Assert.True(last.IsSuccess);
        Assert.Null(last.Data!.NextCursor);
        Assert.Single(capture.Writes);
        Assert.Single(capture.Statistics);
    }
}
