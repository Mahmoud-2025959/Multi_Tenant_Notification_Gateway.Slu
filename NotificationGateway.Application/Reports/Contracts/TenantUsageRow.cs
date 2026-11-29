using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;

namespace NotificationGateway.Application.Reports;

public sealed record TenantUsageRow(Guid TenantId, string TenantCode, int Notifications, int Deliveries, int Delivered, int Failed, int DeadLettered);
