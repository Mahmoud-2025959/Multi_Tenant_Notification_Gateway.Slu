using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Multi_Tenant_Notification_Gateway.Auth;
using NotificationGateway.Application.Reports;

namespace Multi_Tenant_Notification_Gateway.Controllers;

[ApiController]
[Route("api/tenants/{tenantId}/reports")]
[Authorize(Policy = Policies.TenantAdmin)]
public sealed class NotificationReportsController(ReportService service, TimeProvider clock) : ControllerBase
{
    /// <summary>Totals, success/failure rates, status by channel, retries, dead letters, quota consumption.</summary>
    [HttpGet("summary")]
    public Task<DeliverySummaryReport> Summary([FromQuery] ReportQuery query, CancellationToken ct) =>
        service.DeliverySummaryAsync(query.ToFilter(clock), ct);

    /// <summary>Per provider: calls, accepted, failures, uncertain, skipped (circuit open), latency.</summary>
    [HttpGet("providers")]
    public Task<IReadOnlyList<ProviderPerformanceRow>> Providers([FromQuery] ReportQuery query, CancellationToken ct) =>
        service.ProviderPerformanceAsync(query.ToFilter(clock), ct);

    /// <summary>
    /// What the providers bill: accepted calls only, price frozen per call (account price, else catalog list price),
    /// SMS per segment, totals per currency, plus the possible cost of uncertain calls.
    /// </summary>
    [HttpGet("cost")]
    public Task<CostReport> Cost([FromQuery] ReportQuery query, CancellationToken ct) =>
        service.CostEstimateAsync(query.ToFilter(clock), ct);

    [HttpGet("daily-volume")]
    public Task<IReadOnlyList<DailyVolumeRow>> Daily([FromQuery] ReportQuery query, CancellationToken ct) =>
        service.DailyVolumeAsync(query.ToFilter(clock), ct);
}
