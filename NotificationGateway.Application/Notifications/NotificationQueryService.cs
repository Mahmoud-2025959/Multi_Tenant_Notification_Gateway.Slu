using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Abstractions;
using NotificationGateway.Application.Common;
using NotificationGateway.Application.Routing;
using NotificationGateway.Application.Templates;
using NotificationGateway.Domain.Enums;
using NotificationGateway.Domain.Notifications;
using NotificationGateway.Domain.Outbox;
using NotificationGateway.Domain.Quotas;

namespace NotificationGateway.Application.Notifications;
/// <summary>Read side: notification history, delivery details with every attempt, problem deliveries (dead letters).</summary>
public sealed class NotificationQueryService(IApplicationDbContext db, ITenantContext tenant)
{
    public async Task<NotificationDetailDto> GetAsync(Guid id, CancellationToken ct)
    {
        tenant.RequireTenantId();
        var n = await db.Notifications.AsNoTracking()
            .Include(x => x.Deliveries).ThenInclude(d => d.Recipient)
            .FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException(ResourceType.Notification, id);

        var deliveryIds = n.Deliveries.Select(d => d.Id).ToList();
        var attempts = await db.DeliveryAttempts.AsNoTracking().Where(a => deliveryIds.Contains(a.DeliveryId))
            .OrderBy(a => a.AttemptNumber).ToListAsync(ct);

        var deliveries = n.Deliveries.OrderBy(d => d.CreatedAt).Select(d => new DeliveryDetailDto(
            d.Id, d.RecipientId, d.Recipient?.UserId, d.Channel, d.Status, d.AttemptCount, d.MaxAttempts, d.LastProviderKey, d.ProviderMessageId,
            d.LastError, Mask(d.Channel, d.Address), d.Subject, d.Language, d.TemplateVersion, d.CreatedAt, d.SentAt, d.DeliveredAt, d.NextAttemptAt,
            attempts.Where(a => a.DeliveryId == d.Id).Select(a => new DeliveryAttemptDto(a.AttemptNumber, a.ProviderKey, a.ProviderConfigurationId,
                a.Outcome, a.ProviderMessageId, a.ErrorCode, a.ErrorMessage, a.HttpStatus, a.StartedAt, a.DurationMs,
                a.BillableUnits, a.Cost, a.CostCurrency)).ToList())).ToList();

        return new NotificationDetailDto(n.Id, n.NotificationType, n.TemplateCode, n.Priority, n.IdempotencyKey, n.CorrelationId, n.RequestedBy,
            n.CreatedAt, OverallStatus(n.Deliveries), deliveries);
    }

    private static readonly Dictionary<string, Func<IQueryable<Notification>, bool, IQueryable<Notification>>> NotificationSort = PagingExtensions.Fields(
        (SortFields.CreatedAt, PagingExtensions.By<Notification, DateTimeOffset>(n => n.CreatedAt)),
        (SortFields.Priority, PagingExtensions.By<Notification, NotificationPriority>(n => n.Priority)),
        (SortFields.NotificationType, PagingExtensions.By<Notification, string>(n => n.NotificationType)),
        (SortFields.TemplateCode, PagingExtensions.By<Notification, string>(n => n.TemplateCode)));

    private static readonly Dictionary<string, Func<IQueryable<NotificationDelivery>, bool, IQueryable<NotificationDelivery>>> DeliverySort = PagingExtensions.Fields(
        (SortFields.UpdatedAt, PagingExtensions.By<NotificationDelivery, DateTimeOffset>(d => d.UpdatedAt)),
        (SortFields.CreatedAt, PagingExtensions.By<NotificationDelivery, DateTimeOffset>(d => d.CreatedAt)),
        (SortFields.AttemptCount, PagingExtensions.By<NotificationDelivery, int>(d => d.AttemptCount)),
        (SortFields.Channel, PagingExtensions.By<NotificationDelivery, NotificationChannel>(d => d.Channel)));

    public async Task<PagedResult<NotificationListItemDto>> ListAsync(NotificationQuery q, CancellationToken ct)
    {
        tenant.RequireTenantId();

        var query = db.Notifications.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q.NotificationType)) query = query.Where(n => n.NotificationType == q.NotificationType);
        if (!string.IsNullOrWhiteSpace(q.TemplateCode)) query = query.Where(n => n.TemplateCode == q.TemplateCode);
        if (!string.IsNullOrWhiteSpace(q.CorrelationId)) query = query.Where(n => n.CorrelationId == q.CorrelationId);
        if (q.From is not null) query = query.Where(n => n.CreatedAt >= q.From);
        if (q.To is not null) query = query.Where(n => n.CreatedAt < q.To);
        if (q.Status is not null) query = query.Where(n => n.Deliveries.Any(d => d.Status == q.Status));
        if (q.Channel is not null) query = query.Where(n => n.Deliveries.Any(d => d.Channel == q.Channel));
        if (!string.IsNullOrWhiteSpace(q.ProviderKey)) query = query.Where(n => n.Deliveries.Any(d => d.LastProviderKey == q.ProviderKey));
        if (q.Priority is not null) query = query.Where(n => n.Priority == q.Priority);
        if (!string.IsNullOrWhiteSpace(q.RecipientUserId)) query = query.Where(n => n.Deliveries.Any(d => d.Recipient.UserId == q.RecipientUserId));
        if (q.Term is { } term)
            query = query.Where(n => n.NotificationType.Contains(term) || n.TemplateCode.Contains(term)
                                     || (n.CorrelationId != null && n.CorrelationId.Contains(term))
                                     || (n.IdempotencyKey != null && n.IdempotencyKey.Contains(term))
                                     || (n.RequestedBy != null && n.RequestedBy.Contains(term))
                                     || n.Deliveries.Any(d => d.Recipient.UserId != null && d.Recipient.UserId.Contains(term)));

        return await query.SortBy(q, NotificationSort, SortFields.CreatedAt, defaultDescending: true)
            .Select(n => new NotificationListItemDto(n.Id, n.NotificationType, n.TemplateCode, n.Priority, n.CreatedAt,
                n.Deliveries.Count(),
                n.Deliveries.Count(d => d.Status == DeliveryStatus.Sent || d.Status == DeliveryStatus.Delivered),
                n.Deliveries.Count(d => d.Status == DeliveryStatus.Failed || d.Status == DeliveryStatus.DeadLettered),
                n.Deliveries.Count(d => d.Status == DeliveryStatus.Queued || d.Status == DeliveryStatus.Retrying
                                        || d.Status == DeliveryStatus.Processing || d.Status == DeliveryStatus.Accepted)))
            .ToPagedAsync(q, ct);
    }

    public async Task<PagedResult<DeliveryDetailDto>> ListProblemDeliveriesAsync(ProblemDeliveryQuery q, CancellationToken ct)
    {
        tenant.RequireTenantId();
        var query = db.Deliveries.AsNoTracking().Include(d => d.Recipient).AsQueryable();
        query = q.Status is not null
            ? query.Where(d => d.Status == q.Status)
            : query.Where(d => d.Status == DeliveryStatus.DeadLettered || d.Status == DeliveryStatus.Uncertain || d.Status == DeliveryStatus.Failed);
        if (q.Channel is not null) query = query.Where(d => d.Channel == q.Channel);
        if (!string.IsNullOrWhiteSpace(q.ProviderKey)) query = query.Where(d => d.LastProviderKey == q.ProviderKey);
        if (q.From is not null) query = query.Where(d => d.CreatedAt >= q.From);
        if (q.To is not null) query = query.Where(d => d.CreatedAt < q.To);
        if (q.Term is { } term)
            query = query.Where(d => (d.Recipient.UserId != null && d.Recipient.UserId.Contains(term))
                                     || (d.LastProviderKey != null && d.LastProviderKey.Contains(term))
                                     || (d.ProviderMessageId != null && d.ProviderMessageId.Contains(term))
                                     || (d.LastError != null && d.LastError.Contains(term)));

        var page = await query.SortBy(q, DeliverySort, SortFields.UpdatedAt, defaultDescending: true).ToPagedAsync(q, ct);
        return page.Map(d => new DeliveryDetailDto(d.Id, d.RecipientId, d.Recipient?.UserId, d.Channel, d.Status,
            d.AttemptCount, d.MaxAttempts, d.LastProviderKey, d.ProviderMessageId, d.LastError, Mask(d.Channel, d.Address), d.Subject, d.Language,
            d.TemplateVersion, d.CreatedAt, d.SentAt, d.DeliveredAt, d.NextAttemptAt, Array.Empty<DeliveryAttemptDto>()));
    }

    internal static string OverallStatus(IEnumerable<NotificationDelivery> deliveries)
    {
        var list = deliveries.ToList();
        if (list.Count == 0) return OverallStatuses.Empty;
        if (list.All(d => d.Status == DeliveryStatus.Delivered)) return OverallStatuses.Delivered;
        if (list.Any(d => !d.IsTerminal && d.Status != DeliveryStatus.Sent && d.Status != DeliveryStatus.Uncertain)) return OverallStatuses.InProgress;
        if (list.All(d => d.Status is DeliveryStatus.Failed or DeliveryStatus.DeadLettered or DeliveryStatus.Cancelled or DeliveryStatus.Suppressed))
            return OverallStatuses.Failed;
        if (list.Any(d => d.Status is DeliveryStatus.Failed or DeliveryStatus.DeadLettered)) return OverallStatuses.PartiallyDelivered;
        return OverallStatuses.Sent;
    }

    /// <summary>Addresses are personal data: shown masked in API responses and logs.</summary>
    internal static string? Mask(NotificationChannel channel, string? address)
    {
        if (string.IsNullOrEmpty(address)) return address;
        if (channel is NotificationChannel.InApp or NotificationChannel.SignalR) return address;
        if (address.Length <= 4) return MessageFormatting.FullMask;
        var at = address.IndexOf('@');
        return at > 1 ? address[0] + new string('*', at - 1) + address[at..] : new string('*', address.Length - 4) + address[^4..];
    }
}
