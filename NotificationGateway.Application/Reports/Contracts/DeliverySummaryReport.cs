using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;
using NotificationGateway.Application.Settings;

namespace NotificationGateway.Application.Reports;

public sealed record DeliverySummaryReport(
    DateTimeOffset From, DateTimeOffset To, int TotalNotifications, int TotalDeliveries, double SuccessRate, double FailureRate,
    int DeadLettered, int Uncertain, int DeliveriesRetried, int TotalRetries, IReadOnlyList<ChannelStatusCount> ByChannelAndStatus,
    IReadOnlyList<QuotaDto> QuotaConsumption);
