using Backend.Domain.Entities;
using System.Linq.Expressions;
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
        async Task<List<SearchHit>> FindAsync(SearchSql source)
        {
            var lane = query.Continuation?.Lanes[source.Type];
            if (!types.Contains(source.Type) || lane?.Finished == true) return [];
            var size = query.Options.Size(source.Type, limit);
            return await db.Database.SqlQueryRaw<SearchHit>(source.Build(query.Options),
                SearchSql.Parameters(query, size + 1, lane?.Seen)).ToListAsync(cancellationToken);
        }

        SearchSection<T> Section<T>(SearchType type, List<SearchHit> hits, Dictionary<Guid, T> items)
        {
            var size = query.Options.Size(type, limit);
            var total = query.Continuation?.Lanes[type].Total ?? hits.FirstOrDefault()?.Total ?? 0;
            return new(total, hits.Take(size).Select(hit => items[hit.Id]).ToArray(), hits.Count > size);
        }

        var videos = await FindAsync(SearchSources.Publications(VideoContentType.Video));
        var shorts = await FindAsync(SearchSources.Publications(VideoContentType.Short));
        var channels = await FindAsync(SearchSources.Channels);
        var categories = await FindAsync(SearchSources.Categories);

        var ids = videos.Take(query.Options.Size(SearchType.Video, limit))
            .Concat(shorts.Take(query.Options.Size(SearchType.Short, limit))).Select(hit => hit.Id).ToArray();
        Dictionary<Guid, VideoCardResponse> cards = ids.Length == 0 ? [] :
            await db.Videos.Where(v => ids.Contains(v.Id)).Select(VideoFeedHelper.CardProjection)
                .ToDictionaryAsync(v => v.VideoId, cancellationToken);

        var channelIds = channels.Take(query.Options.Size(SearchType.Channel, limit)).Select(hit => hit.Id).ToArray();
        Dictionary<Guid, SearchChannel> authors = channels.Count == 0 ? [] :
            await ChannelCards(db, channelIds).ToDictionaryAsync(c => c.Id, cancellationToken);

        var categoryIds = categories.Take(query.Options.Size(SearchType.Category, limit)).Select(hit => hit.Id).ToArray();
        Dictionary<Guid, SearchCategory> catalog = categories.Count == 0 ? [] :
            await CategoryCards(db, categoryIds).ToDictionaryAsync(c => c.Id, cancellationToken);

        return new SearchResponse
        {
            Videos = Section(SearchType.Video, videos, cards),
            Shorts = Section(SearchType.Short, shorts, cards),
            Channels = Section(SearchType.Channel, channels, authors),
            Categories = Section(SearchType.Category, categories, catalog)
        };
    }

    private static readonly Expression<Func<Video, bool>> PublicPreview = v =>
        v.Status == VideoStatus.Ready && v.Visibility == VideoVisibility.Public &&
        v.Channel != null && v.Channel.UserId == v.AuthorId && v.Author != null &&
        (v.Author.PrivacySettings == null ||
            (v.Author.PrivacySettings.IsProfilePublic && v.Author.PrivacySettings.IsDiscoverable));

    internal static IQueryable<SearchChannel> ChannelCards(ApplicationDbContext context, Guid[] ids) =>
        context.Channels.Where(c => ids.Contains(c.Id))
            .Select(c => new SearchChannel(c.Id, c.Name, c.Slug, c.Description, c.AvatarUrl,
                c.Subscriptions.LongCount())
            {
                BannerUrl = c.BannerUrl,
                Publications = c.Videos.AsQueryable().Where(PublicPreview)
                    .OrderByDescending(v => v.PublishedAt ?? v.CreatedAt).ThenByDescending(v => v.Id)
                    .Take(4).Select(VideoFeedHelper.CardProjection).ToList()
            });

    internal static IQueryable<SearchCategory> CategoryCards(ApplicationDbContext context, Guid[] ids) =>
        context.Categories.Where(c => ids.Contains(c.Id))
            .Select(c => new SearchCategory
            {
                Id = c.Id, Name = c.Name, Description = c.Description,
                Videos = c.Videos.AsQueryable().Where(PublicPreview).Where(v => v.ContentType == VideoContentType.Video)
                    .OrderByDescending(v => v.PublishedAt ?? v.CreatedAt).ThenByDescending(v => v.Id)
                    .Take(4).Select(VideoFeedHelper.CardProjection).ToList()
            });
}
