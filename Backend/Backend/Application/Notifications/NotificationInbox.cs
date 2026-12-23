using System.Globalization;
using Backend.Application.Common;
using Backend.Application.Contracts.Notifications;
using Backend.Application.Helpers;
using Backend.Domain.Entities;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Notifications;

public sealed class NotificationInbox(ApplicationDbContext db)
{
    internal const int MaximumBatchSize = 100;

    public async Task<OperationResult<NotificationPageResponse>> ListAsync(
        Guid recipientId, string? cursor, int? limit, CancellationToken token)
    {
        var query = Visible(recipientId);
        if (!string.IsNullOrWhiteSpace(cursor))
        {
            if (!CursorCodec.TryDecode(cursor, 2, out var fields) ||
                !long.TryParse(fields[0], NumberStyles.None, CultureInfo.InvariantCulture, out var ticks) ||
                ticks < DateTime.MinValue.Ticks || ticks > DateTime.MaxValue.Ticks ||
                !Guid.TryParseExact(fields[1], "N", out var id))
            {
                return OperationResult<NotificationPageResponse>.BadRequest("Некорректный курсор");
            }

            var before = new DateTime(ticks, DateTimeKind.Utc);
            query = query.Where(item => item.CreatedAt < before ||
                (item.CreatedAt == before && item.Id.CompareTo(id) < 0));
        }

        var size = Math.Clamp(limit ?? 20, 1, 50);
        var items = await query.OrderByDescending(item => item.CreatedAt).ThenByDescending(item => item.Id)
            .Select(item => new NotificationResponse(item.Id, item.Kind, item.CreatedAt, item.ReadAt,
                item.ActorId, item.VideoId, item.CommentId, item.ChannelId))
            .Take(size + 1).ToListAsync(token);
        var hasMore = items.Count > size;
        if (hasMore) items.RemoveAt(size);

        var next = hasMore ? CursorCodec.Encode(
            items[^1].CreatedAt.Ticks.ToString(CultureInfo.InvariantCulture), items[^1].Id.ToString("N")) : null;
        return OperationResult<NotificationPageResponse>.Success(new(items, next, hasMore));
    }

    public Task<int> UnreadCountAsync(Guid recipientId, CancellationToken token) =>
        Visible(recipientId).CountAsync(item => item.ReadAt == null, token);

    public async Task<int> ReadAsync(Guid recipientId, IReadOnlyList<Guid>? ids, CancellationToken token)
    {
        var query = Visible(recipientId).Where(item => item.ReadAt == null);
        if (ids != null) query = query.Where(item => ids.Contains(item.Id));
        var now = DateTime.UtcNow;
        if (db.Database.IsRelational())
        {
            return await query.ExecuteUpdateAsync(setters => setters.SetProperty(item => item.ReadAt, now), token);
        }

        var rows = await query.AsTracking().ToListAsync(token);
        foreach (var item in rows) item.ReadAt = now;
        await db.SaveChangesAsync(token);
        return rows.Count;
    }

    public async Task<bool> DeleteAsync(Guid recipientId, Guid id, CancellationToken token)
    {
        var query = Visible(recipientId).Where(item => item.Id == id);
        var now = DateTime.UtcNow;
        if (db.Database.IsRelational())
        {
            return await query.ExecuteUpdateAsync(setters => setters.SetProperty(item => item.DeletedAt, now), token) != 0;
        }

        var item = await query.AsTracking().SingleOrDefaultAsync(token);
        if (item == null) return false;
        item.DeletedAt = now;
        await db.SaveChangesAsync(token);
        return true;
    }

    private IQueryable<UserNotification> Visible(Guid recipientId) =>
        NotificationPolicy.Visible(db.UserNotifications.AsNoTracking().Where(item =>
            item.RecipientId == recipientId && item.InApp && item.DeletedAt == null));
}
