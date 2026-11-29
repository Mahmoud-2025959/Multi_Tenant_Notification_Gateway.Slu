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

    public ReportFilter ToFilter(TimeProvider clock)
    {
        var end = To ?? clock.GetUtcNow();
        var start = From ?? end.AddDays(-30);
        if (start >= end) throw RequestValidationException.For("from", "'from' must be before 'to'.");
        if (end - start > TimeSpan.FromDays(366)) throw RequestValidationException.For("from", "The range is limited to one year.");
        return new ReportFilter(start, end, Channel, Provider, NotificationType, Status);
    }
}
