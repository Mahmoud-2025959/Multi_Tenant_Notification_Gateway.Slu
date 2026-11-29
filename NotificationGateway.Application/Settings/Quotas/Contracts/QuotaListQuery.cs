using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Settings;

/// <summary>Tenant quotas filters. Search: channel name ("all" matches the all-channels quota).</summary>
public sealed class QuotaListQuery : PageQuery
{
    public NotificationChannel? Channel { get; set; }
    public QuotaPeriod? Period { get; set; }
    /// <summary>Only quotas whose usage is at least this percentage (e.g. 80 = near or over the limit).</summary>
    public double? MinUsagePercent { get; set; }
}
