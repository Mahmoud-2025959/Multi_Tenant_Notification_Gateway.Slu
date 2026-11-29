using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Reports;

/// <summary>Common filters (spec §5.H): date range, channel, provider, notification type, status.</summary>
public sealed record ReportFilter(
    DateTimeOffset From, DateTimeOffset To, NotificationChannel? Channel = null, string? ProviderKey = null,
    string? NotificationType = null, DeliveryStatus? Status = null);
