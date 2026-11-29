using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Settings;

/// <summary>PUT /quotas: creates the quota for (channel, period) or replaces its limit.</summary>
public sealed record UpsertQuotaRequest(NotificationChannel? Channel, QuotaPeriod Period, long Limit);
