using NotificationGateway.Application.Common;
using NotificationGateway.Application.Reports;
using NotificationGateway.Domain.Enums;

namespace Multi_Tenant_Notification_Gateway.Controllers;

/// <summary>Query-string filters shared by every report (spec §5.H).</summary>
public sealed class ReportQuery
{
    public DateTimeOffset? From { get; set; }
    public DateTimeOffset? To { get; set; }
    public NotificationChannel? Channel { get; set; }
    public string? Provider { get; set; }
    public string? NotificationType { get; set; }
    public DeliveryStatus? Status { get; set; }

    /// <summary>Period used when "from" is not given.</summary>
    public static readonly TimeSpan DefaultRange = TimeSpan.FromDays(30);

    /// <summary>Longest period one report may cover.</summary>
    public static readonly TimeSpan MaxRange = TimeSpan.FromDays(366);

    public ReportFilter ToFilter(TimeProvider clock)
    {
        var end = To ?? clock.GetUtcNow();
        var start = From ?? end - DefaultRange;
        if (start >= end) throw RequestValidationException.For(ValidationFields.From, AppMessages.Reports.RangeOrder);
        if (end - start > MaxRange) throw RequestValidationException.For(ValidationFields.From, AppMessages.Reports.RangeTooLong);
        return new ReportFilter(start, end, Channel, Provider, NotificationType, Status);
    }
}
