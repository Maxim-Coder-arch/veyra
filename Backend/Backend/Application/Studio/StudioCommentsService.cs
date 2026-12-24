using Backend.Application.Common;
using Backend.Application.Contracts.Studio;
using Backend.Application.Helpers;
using Backend.Domain.Entities;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Studio;

public sealed class StudioCommentsService(ApplicationDbContext db)
{
    public async Task<OperationResult<StudioCommentsResponse>> ReadAsync(
        Guid ownerId, int page, int limit, Guid? focus, CancellationToken token, StudioCommentFilters? filters = null)
    {
        filters ??= new StudioCommentFilters();
        if (page is < 1 or > 1_000_000 || limit is < 1 or > 50)
            return OperationResult<StudioCommentsResponse>.BadRequest("Некорректная пагинация комментариев");

        if (filters.Search is { Length: > 160 } || filters.ContentType is { } type && !Enum.IsDefined(type) ||
            filters.Status is not ("published" or "deleted") || filters.Reply is not ("all" or "answered" or "unanswered") ||
            filters.Sort is not ("new" or "old"))
            return OperationResult<StudioCommentsResponse>.BadRequest("Некорректные фильтры комментариев");

        var owner = await StudioAnalyticsOwner.FindAsync(db, ownerId, token);
        if (owner == null) return OperationResult<StudioCommentsResponse>.NotFound();

        var comments = StudioCommentsQuery.ForOwner(db, ownerId, owner.ChannelId, DateTime.UtcNow).AsNoTracking();
        var filtered = StudioCommentsQuery.Filter(comments, filters, ownerId, db.Database.IsNpgsql());
        var ordered = StudioCommentsQuery.Sort(filtered, filters.Sort).Skip((page - 1) * limit).Take(limit + 1);
        var rows = await StudioCommentsQuery.Project(ordered, ownerId).ToListAsync(token);
        var selected = focus is { } id
            ? await StudioCommentsQuery.Project(comments.Where(item => item.Id == id), ownerId).SingleOrDefaultAsync(token)
            : null;

        return OperationResult<StudioCommentsResponse>.Success(new StudioCommentsResponse(
            rows.Take(limit).Select(Normalize).ToArray(), selected == null ? null : Normalize(selected), page, rows.Count > limit));
    }

    internal async Task<IQueryable<Comment>> ForOwnerAsync(Guid ownerId, CancellationToken token)
    {
        var owner = await StudioAnalyticsOwner.FindAsync(db, ownerId, token);
        return owner == null ? db.Comments.Where(_ => false) :
            StudioCommentsQuery.ForOwner(db, ownerId, owner.ChannelId, DateTime.UtcNow);
    }

    private static StudioComment Normalize(StudioComment item) => item with
    {
        AuthorAvatarUrl = item.IsDeleted ? null : UserProfileHelper.NormalizeAvatarUrl(item.AuthorId, item.AuthorAvatarUrl)
    };
}
