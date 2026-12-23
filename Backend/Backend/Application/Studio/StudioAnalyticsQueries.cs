using Backend.Application.Contracts.Studio;
using Backend.Domain.Entities;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Studio;

internal sealed record StudioAnalyticsOwner(Guid ChannelId, Guid OwnerId, DateTime CreatedAt)
{
    internal static Task<StudioAnalyticsOwner?> FindAsync(ApplicationDbContext db, Guid ownerId, CancellationToken token) =>
        db.Channels.Where(channel => channel.UserId == ownerId && channel.User != null)
            .Select(channel => new StudioAnalyticsOwner(channel.Id, ownerId, channel.User!.CreatedAt))
            .SingleOrDefaultAsync(token);

    internal IQueryable<Video> Videos(ApplicationDbContext db) =>
        db.Videos.AsNoTracking().Where(video => video.AuthorId == OwnerId && video.ChannelId == ChannelId);
}

internal static class StudioAnalyticsQueries
{
    internal static IQueryable<VideoView> Views(ApplicationDbContext db, IQueryable<Guid> videos, DateTime from, DateTime until) =>
        db.VideoViews.AsNoTracking().Where(item => item.IsQualified && item.QualifiedAt != null &&
            item.QualifiedAt >= from && item.QualifiedAt < until && videos.Contains(item.VideoId));

    internal static IQueryable<Comment> Comments(ApplicationDbContext db, IQueryable<Guid> videos, Guid ownerId, DateTime from, DateTime until) =>
        db.Comments.AsNoTracking().Where(item => !item.IsDeleted && item.CreatedAt >= from && item.CreatedAt < until &&
            videos.Contains(item.VideoId) && (item.AuthorId == ownerId || item.Author == null ||
                item.Author.PrivacySettings == null || item.Author.PrivacySettings.IsProfilePublic));
    internal static IQueryable<WatchDay> DailyViews(IQueryable<VideoView> views) =>
        views.GroupBy(item => item.QualifiedAt!.Value.Date)
            .Select(day => new WatchDay(day.Key, day.LongCount(), day.Sum(item => (long)item.WatchedSeconds)));

    internal static StudioWatchCounts SumViews(Dictionary<DateTime, WatchDay> days, DateTime from, DateTime until)
    {
        long count = 0, seconds = 0;
        for (var day = from.Date; day < until; day = day.AddDays(1))
        {
            if (!days.TryGetValue(day, out var item)) continue;
            count += item.Count;
            seconds += item.Seconds;
        }
        return new StudioWatchCounts(count, seconds);
    }

    internal sealed record WatchDay(DateTime Date, long Count, long Seconds);
}
