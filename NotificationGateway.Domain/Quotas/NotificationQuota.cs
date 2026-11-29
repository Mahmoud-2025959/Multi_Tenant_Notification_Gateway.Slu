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
        if (limit < 0) throw new DomainException(DomainMessages.Quota.NegativeLimit);
        TenantId = tenantId;
        Channel = channel;
        Period = period;
        Limit = limit;
    }

    /// <summary>Counter key of a quota that covers every channel (see <see cref="QuotaUsage"/>).</summary>
    public const string AllChannelsKey = "*";

    /// <summary>Counter key of this quota: the channel name, or <see cref="AllChannelsKey"/>.</summary>
    public string ChannelKey => CounterKey(Channel);

    public static string CounterKey(NotificationChannel? channel) => channel?.ToString() ?? AllChannelsKey;

    public Guid TenantId { get; private set; }
    public NotificationChannel? Channel { get; private set; }
    public QuotaPeriod Period { get; private set; }
    public long Limit { get; private set; }

    public void UpdateLimit(long limit)
    {
        if (limit < 0) throw new DomainException(DomainMessages.Quota.NegativeLimit);
        Limit = limit;
    }

    /// <summary>Raises (positive delta) or lowers (negative delta) the limit. The result can never be negative.</summary>
    public void AdjustLimit(long delta)
    {
        var next = Limit + delta;
        if (next < 0) throw new DomainException(DomainMessages.Quota.LimitBelowZero, -delta, Limit);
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
        QuotaPeriod.Daily => utcNow.UtcDateTime.ToString(DomainDefaults.DailyPeriodKeyFormat),
        QuotaPeriod.Monthly => utcNow.UtcDateTime.ToString(DomainDefaults.MonthlyPeriodKeyFormat),
        _ => throw new ArgumentOutOfRangeException(nameof(period))
    };
}
