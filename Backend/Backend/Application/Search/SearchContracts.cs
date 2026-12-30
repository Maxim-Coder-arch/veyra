using Backend.Application.Contracts.Categories;
using Backend.Application.Contracts.Videos;

namespace Backend.Application.Search;

public enum SearchType { Video, Short, Channel, Category }

public sealed record SearchChannel(Guid Id, string Name, string Slug, string? Description,
    string? AvatarUrl, long SubscribersCount)
{
    public string? BannerUrl { get; init; }
    public IReadOnlyList<VideoCardResponse> Publications { get; init; } = [];
}

public sealed class SearchCategory : CategoryResponse
{
    public IReadOnlyList<VideoCardResponse> Videos { get; init; } = [];
}

public sealed record SearchSection<T>(long Total, IReadOnlyList<T> Items, bool HasMore = false)
{
    public static SearchSection<T> Empty { get; } = new(0, []);
}

public sealed record SearchResponse
{
    public SearchSection<VideoCardResponse> Videos { get; init; } = SearchSection<VideoCardResponse>.Empty;
    public SearchSection<VideoCardResponse> Shorts { get; init; } = SearchSection<VideoCardResponse>.Empty;
    public SearchSection<SearchChannel> Channels { get; init; } = SearchSection<SearchChannel>.Empty;
    public SearchSection<SearchCategory> Categories { get; init; } = SearchSection<SearchCategory>.Empty;
    public string? NextCursor { get; init; }
    public long Total => Videos.Total + Shorts.Total + Channels.Total + Categories.Total;
}

public sealed record SearchQuery(string Text, string[] Terms, string? Alternate, bool AllowFuzzy)
{
    internal SearchContinuation? Continuation { get; init; }
    public SearchOptions Options { get; init; } = new();
    public DateTime AsOf { get; init; } = DateTime.UtcNow;
}

public interface ISearchProvider
{
    Task<SearchResponse> SearchAsync(SearchQuery query, IReadOnlySet<SearchType> types,
        int limit, CancellationToken cancellationToken);
}
