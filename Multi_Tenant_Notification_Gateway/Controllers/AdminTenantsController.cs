using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Multi_Tenant_Notification_Gateway.Auth;
using NotificationGateway.Application.Common;
using NotificationGateway.Application.Settings;

namespace Multi_Tenant_Notification_Gateway.Controllers;

/// <summary>Platform operator: tenant onboarding + policies.</summary>
[ApiController]
[Route("api/admin/tenants")]
[Authorize(Policy = Policies.SystemAdmin)]
public sealed class AdminTenantsController(TenantAdminService service) : ControllerBase
{
    /// <summary>?search=(code/name)&amp;isActive=&amp;defaultLanguage=&amp;page=&amp;pageSize=&amp;sortBy=code|name|createdAt|isActive&amp;sortDir=asc|desc</summary>
    [HttpGet]
    public Task<PagedResult<TenantDto>> List([FromQuery] TenantListQuery query, CancellationToken ct) => service.ListAsync(query, ct);

    [HttpGet("{id:guid}")]
    public Task<TenantDto> Get(Guid id, CancellationToken ct) => service.GetAsync(id, ct);

    [HttpPost]
    public async Task<ActionResult<TenantDto>> Create(CreateTenantRequest request, CancellationToken ct)
    {
        var tenant = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = tenant.Id }, tenant);
    }

    [HttpPut("{id:guid}/policies")]
    public Task<TenantDto> UpdatePolicies(Guid id, UpdateTenantPoliciesRequest request, CancellationToken ct) => service.UpdatePoliciesAsync(id, request, ct);

    [HttpPost("{id:guid}/activate")]
    public async Task<IActionResult> Activate(Guid id, CancellationToken ct) { await service.SetActiveAsync(id, true, ct); return NoContent(); }

    [HttpPost("{id:guid}/deactivate")]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct) { await service.SetActiveAsync(id, false, ct); return NoContent(); }
}
