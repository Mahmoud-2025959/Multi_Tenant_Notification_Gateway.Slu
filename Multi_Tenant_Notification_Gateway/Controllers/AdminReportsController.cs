using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Multi_Tenant_Notification_Gateway.Auth;
using NotificationGateway.Application.Common;
using NotificationGateway.Application.Reports;

namespace Multi_Tenant_Notification_Gateway.Controllers;

/// <summary>Platform-wide usage per tenant (filter by tenant = pick the row, or use the tenant reports above).</summary>
[ApiController]
[Route("api/admin/reports")]
[Authorize(Policy = Policies.SystemAdmin)]
public sealed class AdminReportsController(AdminReportService service, TimeProvider clock) : ControllerBase
{
    /// <summary>?from=&amp;to=&amp;search=(tenant code)&amp;page=&amp;pageSize=&amp;sortBy=deliveries|notifications|delivered|failed|deadLettered|tenantCode</summary>
    [HttpGet("tenant-usage")]
    public Task<PagedResult<TenantUsageRow>> TenantUsage([FromQuery] ReportQuery query, [FromQuery] PageQuery paging, CancellationToken ct)
    {
        var f = query.ToFilter(clock);
        return service.TenantUsageAsync(f.From, f.To, paging, ct);
    }
}
