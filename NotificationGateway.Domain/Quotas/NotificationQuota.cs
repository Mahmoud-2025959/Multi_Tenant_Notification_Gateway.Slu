using NotificationGateway.Domain.Common;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Domain.Quotas;

/// <summary>
/// Tenant quota: at most <see cref="Limit"/> deliveries per period, optionally per channel (Channel == null = all channels).
/// </summary>
public sealed class NotificationQuota : Entity, ITenantOwned
{
    private NotificationQuota() { }

    public NotificationQuota(Guid tenantId, NotificationChannel? channel, QuotaPeriod period, long limit)
    {
        if (limit < 0) throw new DomainException("quota.limit", "Quota limit must be >= 0.");
        TenantId = tenantId;
        Channel = channel;
        Period = period;
        Limit = limit;
    }

    public Guid TenantId { get; private set; }
    public NotificationChannel? Channel { get; private set; }
    public QuotaPeriod Period { get; private set; }
    public long Limit { get; private set; }

    public void UpdateLimit(long limit)
    {
        if (limit < 0) throw new DomainException("quota.limit", "Quota limit must be >= 0.");
        Limit = limit;
    }

    /// <summary>Raises (positive delta) or lowers (negative delta) the limit. The result can never be negative.</summary>
    public void AdjustLimit(long delta)
    {
        var next = Limit + delta;
        if (next < 0) throw new DomainException("quota.limit_below_zero", $"Lowering the limit by {-delta} would make it negative (current limit {Limit}).");
        Limit = next;
    }

    /// <summary>UTC instant at which the current period ends and usage starts again from zero.</summary>
    public static DateTimeOffset PeriodEnd(QuotaPeriod period, DateTimeOffset utcNow)
    {
        var d = utcNow.UtcDateTime;
        return period switch
        {
            QuotaPeriod.Daily => new DateTimeOffset(d.Year, d.Month, d.Day, 0, 0, 0, TimeSpan.Zero).AddDays(1),
            QuotaPeriod.Monthly => new DateTimeOffset(d.Year, d.Month, 1, 0, 0, 0, TimeSpan.Zero).AddMonths(1),
            _ => throw new ArgumentOutOfRangeException(nameof(period))
        };
    }

    public static string PeriodKey(QuotaPeriod period, DateTimeOffset utcNow) => period switch
    {
        QuotaPeriod.Daily => utcNow.UtcDateTime.ToString("yyyy-MM-dd"),
        QuotaPeriod.Monthly => utcNow.UtcDateTime.ToString("yyyy-MM"),
        _ => throw new ArgumentOutOfRangeException(nameof(period))
    };
}
