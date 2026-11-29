using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Abstractions;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Reports;

/// <summary>Platform-wide usage per tenant. SystemAdmin only (enforced by the controller policy AND here).</summary>
public sealed class AdminReportService(IApplicationDbContext db, ITenantContext tenant)
{
    /// <summary>Search: tenant code. Sort: deliveries (default, desc), notifications, delivered, failed, deadLettered, tenantCode.</summary>
    public async Task<PagedResult<TenantUsageRow>> TenantUsageAsync(DateTimeOffset from, DateTimeOffset to, PageQuery q, CancellationToken ct)
    {
        IEnumerable<TenantUsageRow> rows = await TenantUsageAsync(from, to, ct);
        if (q.Term is { } term) rows = rows.Where(r => r.TenantCode.Has(term));
        var sort = PagingExtensions.Fields<Func<TenantUsageRow, object?>>(
            ("deliveries", r => r.Deliveries), ("notifications", r => r.Notifications), ("delivered", r => r.Delivered),
            ("failed", r => r.Failed), ("deadLettered", r => r.DeadLettered), ("tenantCode", r => r.TenantCode));
        return rows.SortBy(q, sort, "deliveries", defaultDescending: true).ToPaged(q);
    }

    public async Task<IReadOnlyList<TenantUsageRow>> TenantUsageAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken ct)
    {
        if (!tenant.IsSystemAdmin) throw new TenantAccessDeniedException("System administrators only.");
        using var systemScope = tenant.BeginSystemScope();

        var rows = await db.Deliveries.AsNoTracking()
            .Where(d => d.CreatedAt >= from && d.CreatedAt < to)
            .GroupBy(d => d.TenantId)
            .Select(g => new
            {
                TenantId = g.Key,
                Notifications = g.Select(d => d.NotificationId).Distinct().Count(),
                Deliveries = g.Count(),
                Delivered = g.Count(d => d.Status == DeliveryStatus.Delivered || d.Status == DeliveryStatus.Sent),
                Failed = g.Count(d => d.Status == DeliveryStatus.Failed),
                DeadLettered = g.Count(d => d.Status == DeliveryStatus.DeadLettered)
            })
            .ToListAsync(ct);
        var codes = await db.Tenants.AsNoTracking().ToDictionaryAsync(t => t.Id, t => t.Code, ct);

        return rows.Select(r => new TenantUsageRow(r.TenantId, codes.GetValueOrDefault(r.TenantId, "?"), r.Notifications, r.Deliveries,
            r.Delivered, r.Failed, r.DeadLettered)).OrderByDescending(r => r.Deliveries).ToList();
    }
}
