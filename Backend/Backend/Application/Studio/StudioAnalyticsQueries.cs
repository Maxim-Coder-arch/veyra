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
}
