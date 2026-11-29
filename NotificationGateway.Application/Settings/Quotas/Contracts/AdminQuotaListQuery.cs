using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Settings;

/// <summary>GET /api/admin/quotas filters. Search: tenant code or name.</summary>
public sealed class AdminQuotaListQuery : PageQuery
{
    public Guid? TenantId { get; set; }
    public NotificationChannel? Channel { get; set; }
    public QuotaPeriod? Period { get; set; }
    public double? MinUsagePercent { get; set; }
    public bool? ExceededOnly { get; set; }
}
