using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;

namespace NotificationGateway.Application.Settings;

/// <summary>Quota of one tenant, as seen by the platform operator across all tenants.</summary>
public sealed record TenantQuotaDto(Guid TenantId, string TenantCode, string TenantName, QuotaDto Quota);
