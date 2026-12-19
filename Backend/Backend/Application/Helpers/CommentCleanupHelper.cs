using Backend.Domain.Entities;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Helpers;

/// <summary>
/// Физическое удаление комментариев (при удалении видео или аккаунта).
/// Самоссылка ParentComment настроена на DeleteBehavior.Restrict, поэтому
/// ветка удаляется явно — от самых глубоких ответов к корню, вместе с реакциями.
/// </summary>
internal static class CommentCleanupHelper
{
    public static async Task RemoveBranchesAsync(
        ApplicationDbContext context,
        IReadOnlyCollection<Guid> rootCommentIds,
        CancellationToken cancellationToken)
    {
        if (rootCommentIds.Count == 0)
        {
            return;
        }

        var comments = await CollectWithDescendantsAsync(context, rootCommentIds, cancellationToken);
        if (comments.Count == 0)
        {
            return;
        }

        var commentIds = comments.Select(comment => comment.Id).ToList();
        var reactions = await context.CommentReactions
            .Where(reaction => commentIds.Contains(reaction.CommentId))
            .ToListAsync(cancellationToken);
        if (reactions.Count > 0)
        {
            context.CommentReactions.RemoveRange(reactions);
        }

        // Сначала самые глубокие ответы, затем их родители.
        foreach (var comment in comments.OrderByDescending(comment => comment.Depth))
        {
            context.Comments.Remove(comment);
        }
    }

    private static async Task<List<Comment>> CollectWithDescendantsAsync(
        ApplicationDbContext context,
        IReadOnlyCollection<Guid> rootCommentIds,
        CancellationToken cancellationToken)
    {
        var collected = new Dictionary<Guid, Comment>();
        var frontier = rootCommentIds.Distinct().ToList();

        while (frontier.Count > 0)
        {
            var batch = await context.Comments
                .Where(comment => frontier.Contains(comment.Id) && !collected.ContainsKey(comment.Id))
                .ToListAsync(cancellationToken);

            foreach (var comment in batch)
            {
                collected[comment.Id] = comment;
            }

            var children = await context.Comments
                .AsNoTracking()
                .Where(comment => comment.ParentCommentId != null && frontier.Contains(comment.ParentCommentId.Value))
                .Select(comment => comment.Id)
                .ToListAsync(cancellationToken);

            frontier = children.Where(id => !collected.ContainsKey(id)).Distinct().ToList();
        }

        // Догружаем потомков, чтобы удалять их из трекера с правильной глубиной.
        var missing = collected.Values
            .Where(comment => comment.ParentCommentId != null && !collected.ContainsKey(comment.ParentCommentId.Value))
            .Select(comment => comment.ParentCommentId!.Value)
            .Distinct()
            .ToList();

        while (missing.Count > 0)
        {
            var parents = await context.Comments
                .Where(comment => missing.Contains(comment.Id))
                .ToListAsync(cancellationToken);
            foreach (var parent in parents)
            {
                collected[parent.Id] = parent;
            }

            missing = parents
                .Where(comment => comment.ParentCommentId != null && !collected.ContainsKey(comment.ParentCommentId.Value))
                .Select(comment => comment.ParentCommentId!.Value)
                .Distinct()
                .ToList();
        }

        return collected.Values.ToList();
    }
}
