using Backend.Application.Contracts.Studio;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Studio;

internal static class StudioPublicationAnalyticsQuery
{
    internal static IQueryable<PublicationRow> Rows(ApplicationDbContext db, IQueryable<Video> publications,
        Guid ownerId, DateTime from, DateTime until)
    {
        var ids = publications.Select(video => video.Id);
        var views = StudioAnalyticsQueries.Views(db, ids, from, until).GroupBy(item => item.VideoId)
            .Select(group => new { Id = group.Key, Count = (long?)group.LongCount(), Seconds = (long?)group.Sum(item => (long)item.WatchedSeconds) });
        var reactions = db.VideoReactions.AsNoTracking().Where(item => item.CreatedAt >= from && item.CreatedAt < until && ids.Contains(item.VideoId))
            .GroupBy(item => item.VideoId).Select(group => new { Id = group.Key, Likes = (long?)group.LongCount(item => item.IsLike),
                Dislikes = (long?)group.LongCount(item => !item.IsLike) });
        var comments = StudioAnalyticsQueries.Comments(db, ids, ownerId, from, until).GroupBy(item => item.VideoId)
            .Select(group => new { Id = group.Key, Count = (long?)group.LongCount() });

        return from video in publications
               join view in views on video.Id equals view.Id into allViews
               from view in allViews.DefaultIfEmpty()
               join reaction in reactions on video.Id equals reaction.Id into allReactions
               from reaction in allReactions.DefaultIfEmpty()
               join comment in comments on video.Id equals comment.Id into allComments
               from comment in allComments.DefaultIfEmpty()
               select new PublicationRow
               {
                   Id = video.Id, Title = video.Title, ContentType = video.ContentType,
                   ThumbnailUrl = video.CustomThumbnailKey != null || video.GeneratedThumbnailKey != null
                       ? "/api/videos/" + video.Id.ToString() + "/thumbnail" : video.ThumbnaiUrl,
                   PublishedAt = video.PublishedAt!.Value,
                   Views = view == null ? 0 : view.Count ?? 0,
                   WatchSeconds = view == null ? 0 : view.Seconds ?? 0,
                   Likes = reaction == null ? 0 : reaction.Likes ?? 0,
                   Dislikes = reaction == null ? 0 : reaction.Dislikes ?? 0,
                   Comments = comment == null ? 0 : comment.Count ?? 0
               };
    }

    internal static bool IsSort(string sort) => sort is "views" or "watch" or "likes" or "comments" or "recent";

    internal static IOrderedQueryable<PublicationRow> Sort(IQueryable<PublicationRow> rows, string sort) =>
        (sort switch
        {
            "watch" => rows.OrderByDescending(row => row.WatchSeconds),
            "likes" => rows.OrderByDescending(row => row.Likes),
            "comments" => rows.OrderByDescending(row => row.Comments),
            "recent" => rows.OrderByDescending(row => row.PublishedAt),
            _ => rows.OrderByDescending(row => row.Views)
        }).ThenByDescending(row => row.PublishedAt).ThenByDescending(row => row.Id);

    internal static IQueryable<FormatRow> Formats(IQueryable<PublicationRow> rows) =>
        rows.GroupBy(row => row.ContentType)
            .Select(group => new FormatRow(group.Key, group.Sum(row => row.Views), group.Sum(row => row.WatchSeconds),
                group.Sum(row => row.Likes), group.Sum(row => row.Dislikes), group.Sum(row => row.Comments)));

    internal sealed class PublicationRow
    {
        public Guid Id { get; init; }
        public string Title { get; init; } = "";
        public string? ThumbnailUrl { get; init; }
        public DateTime PublishedAt { get; init; }
        public VideoContentType ContentType { get; init; }
        public long Views { get; init; }
        public long WatchSeconds { get; init; }
        public long Likes { get; init; }
        public long Dislikes { get; init; }
        public long Comments { get; init; }

        internal StudioPublicationAnalytics ToResponse() => new(Id, Title, ThumbnailUrl, PublishedAt, ContentType,
            new StudioPublicationMetrics(Views, WatchSeconds, Likes, Dislikes, Comments));
    }

    internal sealed record FormatRow(VideoContentType ContentType, long Views, long Seconds, long Likes, long Dislikes, long Comments)
    {
        internal StudioPublicationMetrics Metrics() => new(Views, Seconds, Likes, Dislikes, Comments);
    }
}
