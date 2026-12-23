using Backend.Application.Common;
using Backend.Application.Contracts.Studio;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Studio;

public sealed class StudioContentService(ApplicationDbContext db)
{
    public async Task<OperationResult<StudioContentResponse>> ReadAsync(Guid ownerId, CancellationToken token)
    {
        var channelId = await db.Channels.Where(channel => channel.UserId == ownerId)
            .Select(channel => (Guid?)channel.Id).SingleOrDefaultAsync(token);
        if (channelId is null) return OperationResult<StudioContentResponse>.NotFound();

        var videos = db.Videos.AsNoTracking().Where(video => video.ChannelId == channelId && video.AuthorId == ownerId);
        var publications = await StudioContentFilter.Published(videos, DateTime.UtcNow)
            .OrderByDescending(video => video.PublishedAt).ThenByDescending(video => video.Id)
            .Take(5)
            .Select(video => new StudioPublication(
                video.Id, video.Title,
                video.CustomThumbnailKey != null || video.GeneratedThumbnailKey != null
                    ? "/api/videos/" + video.Id.ToString() + "/thumbnail"
                    : video.ThumbnaiUrl,
                video.ContentType, video.PublishedAt!.Value, video.Visibility, video.ViewsCount,
                video.Comments.Count(comment => !comment.IsDeleted && (comment.AuthorId == ownerId ||
                    comment.Author == null || comment.Author.PrivacySettings == null || comment.Author.PrivacySettings.IsProfilePublic)),
                video.Reactions.Count(reaction => reaction.IsLike)))
            .ToListAsync(token);

        var buckets = new List<StudioContentBucket>();
        foreach (var filter in StudioContentFilter.Buckets)
        {
            var matching = StudioContentFilter.Apply(videos, filter);
            var count = await matching.CountAsync(token);
            var rows = await matching.OrderByDescending(video => video.CreatedAt).ThenByDescending(video => video.Id)
                .Take(3).Select(video => new { video.Id, video.Title, video.Status }).ToListAsync(token);
            buckets.Add(new StudioContentBucket(filter, count,
                rows.Select(row => new StudioContentItem(row.Id, row.Title, row.Status.ToString())).ToArray()));
        }

        return OperationResult<StudioContentResponse>.Success(new StudioContentResponse(publications, buckets));
    }
}
