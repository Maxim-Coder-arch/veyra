using Backend.Application.Contracts.Categories;
using Backend.Application.Contracts.Videos;
using Backend.Application.Helpers;
using Backend.Application.Search;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Search;

internal sealed record SearchHit(Guid Id, long Total);

internal sealed class PostgresSearchProvider(ApplicationDbContext db) : ISearchProvider
{
    public async Task<SearchResponse> SearchAsync(SearchQuery query, IReadOnlySet<SearchType> types,
        int limit, CancellationToken cancellationToken)
    {
        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async token =>
        {
            await using var snapshot = await db.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.RepeatableRead, token);
            var response = await ReadAsync(query, types, limit, token);
            await snapshot.CommitAsync(token);
            return response;
        }, cancellationToken);
    }

    private async Task<SearchResponse> ReadAsync(SearchQuery query, IReadOnlySet<SearchType> types,
        int limit, CancellationToken cancellationToken)
    {
        async Task<List<SearchHit>> FindAsync(SearchSql source) =>
            await db.Database.SqlQueryRaw<SearchHit>(source.Build(query.Options), SearchSql.Parameters(query, limit))
                .ToListAsync(cancellationToken);

        var videos = types.Contains(SearchType.Video)
            ? await FindAsync(SearchSources.Publications(VideoContentType.Video)) : [];
        var shorts = types.Contains(SearchType.Short)
            ? await FindAsync(SearchSources.Publications(VideoContentType.Short)) : [];
        var channels = types.Contains(SearchType.Channel) ? await FindAsync(SearchSources.Channels) : [];
        var categories = types.Contains(SearchType.Category) ? await FindAsync(SearchSources.Categories) : [];

        var ids = videos.Concat(shorts).Select(hit => hit.Id).ToArray();
        Dictionary<Guid, VideoCardResponse> cards = ids.Length == 0 ? [] :
            await db.Videos.Where(v => ids.Contains(v.Id)).Select(VideoFeedHelper.CardProjection)
                .ToDictionaryAsync(v => v.VideoId, cancellationToken);

        var channelIds = channels.Select(hit => hit.Id).ToArray();
        Dictionary<Guid, SearchChannel> authors = channels.Count == 0 ? [] :
            await db.Channels.Where(c => channelIds.Contains(c.Id))
                .Select(c => new SearchChannel(c.Id, c.Name, c.Slug, c.Description, c.AvatarUrl,
                    c.Subscriptions.LongCount()))
                .ToDictionaryAsync(c => c.Id, cancellationToken);

        var categoryIds = categories.Select(hit => hit.Id).ToArray();
        Dictionary<Guid, CategoryResponse> catalog = categories.Count == 0 ? [] :
            await db.Categories.Where(c => categoryIds.Contains(c.Id))
                .Select(c => new CategoryResponse { Id = c.Id, Name = c.Name, Description = c.Description })
                .ToDictionaryAsync(c => c.Id, cancellationToken);

        return new SearchResponse
        {
            Videos = Section(videos, cards),
            Shorts = Section(shorts, cards),
            Channels = Section(channels, authors),
            Categories = Section(categories, catalog)
        };
    }

    private static SearchSection<T> Section<T>(List<SearchHit> hits, Dictionary<Guid, T> items) =>
        new(hits.FirstOrDefault()?.Total ?? 0,
            hits.Where(hit => items.ContainsKey(hit.Id)).Select(hit => items[hit.Id]).ToArray());
}
