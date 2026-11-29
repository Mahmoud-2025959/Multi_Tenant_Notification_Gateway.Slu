using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Abstractions;
using NotificationGateway.Application.Common;

namespace NotificationGateway.Application.Inbox;

/// <summary>The InApp channel from the user's side: their own inbox only (tenant filter + user filter).</summary>
public sealed class InboxService(IApplicationDbContext db, ITenantContext tenant, TimeProvider clock)
{
    private static readonly Dictionary<string, Func<IQueryable<NotificationGateway.Domain.Notifications.InAppNotification>, bool,
        IQueryable<NotificationGateway.Domain.Notifications.InAppNotification>>> InboxSort = PagingExtensions.Fields(
        (SortFields.CreatedAt, PagingExtensions.By<NotificationGateway.Domain.Notifications.InAppNotification, DateTimeOffset>(n => n.CreatedAt)),
        (SortFields.IsRead, PagingExtensions.By<NotificationGateway.Domain.Notifications.InAppNotification, bool>(n => n.IsRead)),
        (SortFields.NotificationType, PagingExtensions.By<NotificationGateway.Domain.Notifications.InAppNotification, string>(n => n.NotificationType)));

    public async Task<PagedResult<InboxItemDto>> ListAsync(InboxQuery q, CancellationToken ct)
    {
        var userId = UserId();
        var query = db.InAppNotifications.AsNoTracking().Where(n => n.UserId == userId);
        if (q.UnreadOnly) query = query.Where(n => !n.IsRead);
        if (q.IsRead is not null) query = query.Where(n => n.IsRead == q.IsRead);
        if (!string.IsNullOrWhiteSpace(q.NotificationType)) query = query.Where(n => n.NotificationType == q.NotificationType);
        if (q.From is not null) query = query.Where(n => n.CreatedAt >= q.From);
        if (q.To is not null) query = query.Where(n => n.CreatedAt < q.To);
        if (q.Term is { } term)
            query = query.Where(n => n.Body.Contains(term) || n.NotificationType.Contains(term) || (n.Title != null && n.Title.Contains(term)));

        return await query.SortBy(q, InboxSort, SortFields.CreatedAt, defaultDescending: true)
            .Select(n => new InboxItemDto(n.Id, n.DeliveryId, n.Title, n.Body, n.NotificationType, n.IsRead, n.CreatedAt, n.ReadAt))
            .ToPagedAsync(q, ct);
    }

    public Task<int> UnreadCountAsync(CancellationToken ct)
    {
        var userId = UserId();
        return db.InAppNotifications.CountAsync(n => n.UserId == userId && !n.IsRead, ct);
    }

    public async Task MarkReadAsync(Guid id, CancellationToken ct)
    {
        var userId = UserId();
        var item = await db.InAppNotifications.FirstOrDefaultAsync(n => n.Id == id && n.UserId == userId, ct)
                   ?? throw new NotFoundException(ResourceType.InboxItem, id);
        item.MarkRead(clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
    }

    public async Task<int> MarkAllReadAsync(CancellationToken ct)
    {
        var userId = UserId();
        var now = clock.GetUtcNow();
        var items = await db.InAppNotifications.Where(n => n.UserId == userId && !n.IsRead).Take(1000).ToListAsync(ct);
        foreach (var item in items) item.MarkRead(now);
        await db.SaveChangesAsync(ct);
        return items.Count;
    }

    private string UserId()
    {
        tenant.RequireTenantId();
        return tenant.UserId ?? throw new TenantAccessDeniedException(AppMessages.Access.NoUserId);
    }
}
