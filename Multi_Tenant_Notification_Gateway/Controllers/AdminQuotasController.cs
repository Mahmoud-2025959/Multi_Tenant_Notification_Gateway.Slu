using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Multi_Tenant_Notification_Gateway.Auth;
using NotificationGateway.Application.Common;
using NotificationGateway.Application.Settings;

namespace Multi_Tenant_Notification_Gateway.Controllers;

/// <summary>Platform operator: every tenant's quotas and how close each one is to its limit.</summary>
[ApiController]
[Route("api/admin/quotas")]
[Authorize(Policy = Policies.SystemAdmin)]
public sealed class AdminQuotasController(QuotaSettingsService service) : ControllerBase
{
    /// <summary>
    /// ?search=(tenant code/name)&amp;tenantId=&amp;channel=&amp;period=&amp;minUsagePercent=80&amp;exceededOnly=true
    /// &amp;page=&amp;pageSize=&amp;sortBy=usagePercent|remaining|limit|used|tenantCode
    /// To change one quota: /api/tenants/{tenantId}/quotas/{quotaId} (PATCH, POST reset-usage, DELETE).
    /// </summary>
    [HttpGet]
    public Task<PagedResult<TenantQuotaDto>> List([FromQuery] AdminQuotaListQuery query, CancellationToken ct) => service.ListAllTenantsAsync(query, ct);
}
