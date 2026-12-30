using Microsoft.Extensions.Caching.Memory;

namespace Backend.Application.Search;

internal sealed record SearchIdentity(Guid? Viewer, string Query, string Types, SearchOptions Options, int Limit);
internal sealed record Lane(long Total, Guid[] Seen, bool Finished);
internal sealed record SearchContinuation(SearchIdentity Identity, DateTime AsOf, Dictionary<SearchType, Lane> Lanes);

// Immutable checkpoints keep retries independent. Only identifiers are retained, never stale permissions.
public sealed class SearchContinuations : IDisposable
{
    private readonly MemoryCache cache = new(new MemoryCacheOptions { SizeLimit = 64 * 1024 * 1024 });

    internal SearchContinuation? Read(string cursor, SearchIdentity identity) =>
        Guid.TryParseExact(cursor, "N", out var key) &&
        cache.TryGetValue<SearchContinuation>(key, out var saved) && saved?.Identity == identity ? saved : null;

    internal string Save(SearchIdentity identity, SearchQuery query, SearchResponse page)
    {
        Lane Advance(SearchType type, long total, IEnumerable<Guid> ids, bool more)
        {
            var previous = query.Continuation?.Lanes[type];
            if (previous?.Finished == true) return previous;
            return new(previous?.Total ?? total, [.. previous?.Seen ?? [], .. ids], !more);
        }

        var lanes = new Dictionary<SearchType, Lane>
        {
            [SearchType.Video] = Advance(SearchType.Video, page.Videos.Total,
                page.Videos.Items.Select(v => v.VideoId), page.Videos.HasMore),
            [SearchType.Short] = Advance(SearchType.Short, page.Shorts.Total,
                page.Shorts.Items.Select(v => v.VideoId), page.Shorts.HasMore),
            [SearchType.Channel] = Advance(SearchType.Channel, page.Channels.Total,
                page.Channels.Items.Select(c => c.Id), page.Channels.HasMore),
            [SearchType.Category] = Advance(SearchType.Category, page.Categories.Total,
                page.Categories.Items.Select(c => c.Id), page.Categories.HasMore)
        };
        var key = Guid.NewGuid();
        cache.Set(key, new SearchContinuation(identity, query.AsOf, lanes), new MemoryCacheEntryOptions
        {
            Size = 2048L + lanes.Values.Sum(lane => 16L * lane.Seen.Length),
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(20)
        });
        return key.ToString("N");
    }

    public void Dispose() => cache.Dispose();
}
