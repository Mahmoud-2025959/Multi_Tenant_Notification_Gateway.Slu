using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;

namespace NotificationGateway.Application.Settings;

/// <summary>
/// PATCH /quotas/{id}: give exactly one of <c>Limit</c> (set a new limit) or <c>AdjustBy</c> (+500 raises, -200 lowers).
/// </summary>
public sealed record AdjustQuotaRequest(long? Limit, long? AdjustBy);
