using Backend.Application.Contracts.Studio;
using Backend.Domain.Entities;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Studio;

internal static class StudioCommentsQuery
{
    internal static IQueryable<Comment> ForOwner(ApplicationDbContext db, Guid ownerId, Guid channelId, DateTime now) =>
        db.Comments.Where(item => item.Video != null && item.Video.AuthorId == ownerId && item.Video.ChannelId == channelId &&
            item.Video.Status == Domain.Enums.VideoStatus.Ready && item.Video.PublishedAt != null && item.Video.PublishedAt <= now &&
            (item.AuthorId == ownerId || item.Author == null ||
             item.Author.PrivacySettings == null || item.Author.PrivacySettings.IsProfilePublic));

    internal static IQueryable<Comment> Filter(IQueryable<Comment> query, StudioCommentFilters filters, Guid ownerId, bool postgres)
    {
        if (filters.ContentType is { } type)
            query = query.Where(item => item.Video!.ContentType == type);

        var deleted = filters.Status == "deleted";
        query = query.Where(item => item.IsDeleted == deleted);
        if (filters.Reply == "answered")
            query = query.Where(item => item.Replies.Any(reply => !reply.IsDeleted && reply.AuthorId == ownerId));
        else if (filters.Reply == "unanswered")
            query = query.Where(item => !item.Replies.Any(reply => !reply.IsDeleted && reply.AuthorId == ownerId));

        if (filters.Search?.Trim() is not { Length: > 0 } search)
            return query;

        if (postgres)
        {
            var pattern = "%" + search.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            return query.Where(item =>
                EF.Functions.ILike(item.Video!.Title, pattern, "\\") ||
                (!item.IsDeleted && (EF.Functions.ILike(item.Text, pattern, "\\") ||
                    (item.Author != null && EF.Functions.ILike(item.Author.DisplayName, pattern, "\\")))));
        }

        var term = search.ToUpperInvariant();
        return query.Where(item => item.Video!.Title.ToUpper().Contains(term) ||
            (!item.IsDeleted && (item.Text.ToUpper().Contains(term) ||
                (item.Author != null && item.Author.DisplayName.ToUpper().Contains(term)))));
    }

    internal static IOrderedQueryable<Comment> Sort(IQueryable<Comment> query, string sort) => sort == "old"
        ? query.OrderBy(item => item.CreatedAt).ThenBy(item => item.Id)
        : query.OrderByDescending(item => item.CreatedAt).ThenByDescending(item => item.Id);

    internal static IQueryable<StudioComment> Project(IQueryable<Comment> query, Guid ownerId) =>
        query.Select(item => new StudioComment(item.Id, item.IsDeleted ? string.Empty : item.Text, item.CreatedAt,
            item.IsDeleted ? Guid.Empty : item.AuthorId,
            !item.IsDeleted && item.Author != null ? item.Author.DisplayName : string.Empty,
            !item.IsDeleted && item.Author != null ? item.Author.AvatarUrl : null,
            item.VideoId, item.Video!.Title, item.Video.ContentType, item.ParentCommentId, item.IsDeleted,
            item.Replies.Count(reply => !reply.IsDeleted && (reply.AuthorId == ownerId || reply.Author == null ||
                reply.Author.PrivacySettings == null || reply.Author.PrivacySettings.IsProfilePublic)),
            item.Replies.Any(reply => !reply.IsDeleted && reply.AuthorId == ownerId)));
}
