using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Settings;

/// <summary>
/// One quota with its live usage. <c>Remaining</c> never goes below 0; <c>IsExceeded</c> is true when the limit was lowered
/// below what the tenant had already used this period (new sends are then rejected or deferred by the tenant policy).
/// </summary>
public sealed record QuotaDto(
    Guid Id, NotificationChannel? Channel, QuotaPeriod Period, long Limit, long UsedInCurrentPeriod, long Remaining, double UsagePercent,
    bool IsExceeded, string PeriodKey, DateTimeOffset PeriodEndsAt);
