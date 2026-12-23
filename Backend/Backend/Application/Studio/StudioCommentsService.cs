using Backend.Application.Common;
using Backend.Application.Contracts.Studio;
using Backend.Application.Helpers;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Studio;

public sealed class StudioCommentsService(ApplicationDbContext db)
{
    public async Task<OperationResult<StudioCommentsResponse>> ReadAsync(
        Guid ownerId, int page, int limit, Guid? focus, CancellationToken token)
    {
        if (page is < 1 or > 1_000_000 || limit is < 1 or > 50)
            return OperationResult<StudioCommentsResponse>.BadRequest("Некорректная пагинация комментариев");

        var channelId = await db.Channels.Where(channel => channel.UserId == ownerId)
            .Select(channel => (Guid?)channel.Id).SingleOrDefaultAsync(token);
        if (channelId is null) return OperationResult<StudioCommentsResponse>.NotFound();

        var now = DateTime.UtcNow;
        var comments = db.Comments.AsNoTracking().Where(item => !item.IsDeleted && item.Video != null &&
            item.Video.AuthorId == ownerId && item.Video.ChannelId == channelId && item.Video.Status == VideoStatus.Ready &&
            item.Video.PublishedAt != null && item.Video.PublishedAt <= now &&
            (item.AuthorId == ownerId || item.Author == null ||
             item.Author.PrivacySettings == null || item.Author.PrivacySettings.IsProfilePublic));
        var projected = comments.Select(item => new StudioComment(item.Id, item.Text, item.CreatedAt, item.AuthorId,
            item.Author != null ? item.Author.DisplayName : string.Empty, item.Author != null ? item.Author.AvatarUrl : null,
            item.VideoId, item.Video!.Title, item.Video.ContentType));

        var rows = await projected.OrderByDescending(item => item.CreatedAt).ThenByDescending(item => item.Id)
            .Skip((page - 1) * limit).Take(limit + 1).ToListAsync(token);
        var selected = focus is { } id
            ? await projected.SingleOrDefaultAsync(item => item.Id == id, token)
            : null;

        static StudioComment Normalize(StudioComment item) => item with
        {
            AuthorAvatarUrl = UserProfileHelper.NormalizeAvatarUrl(item.AuthorId, item.AuthorAvatarUrl)
        };

        return OperationResult<StudioCommentsResponse>.Success(new StudioCommentsResponse(
            rows.Take(limit).Select(Normalize).ToArray(), selected == null ? null : Normalize(selected), page, rows.Count > limit));
    }
}
