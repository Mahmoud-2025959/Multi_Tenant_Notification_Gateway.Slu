using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Multi_Tenant_Notification_Gateway.Auth;
using NotificationGateway.Application.Common;
using NotificationGateway.Application.Templates;

namespace Multi_Tenant_Notification_Gateway.Controllers;

/// <summary>
/// Templates (spec §5.E): tenant-owned or shared (SystemAdmin), per channel, Arabic/English, versioned, active/inactive.
/// "Editing" creates version N+1; older versions are deactivated, never changed, so history stays reproducible.
/// </summary>
[ApiController]
[Route("api/tenants/{tenantId}/templates")]
[Authorize(Policy = Policies.TenantAdmin)]
public sealed class NotificationTemplatesController(TemplateService service) : ControllerBase
{
    /// <summary>
    /// ?search=(code/subject/body)&amp;code=&amp;channel=&amp;language=&amp;includeInactive=&amp;scope=shared|tenant
    /// &amp;page=&amp;pageSize=&amp;sortBy=code|createdAt|version|channel|language
    /// </summary>
    [HttpGet]
    public Task<PagedResult<TemplateDto>> List([FromQuery] TemplateListQuery query, CancellationToken ct) => service.ListAsync(query, ct);

    [HttpPost]
    public Task<TemplateDto> CreateVersion(CreateTemplateVersionRequest request, CancellationToken ct) => service.CreateVersionAsync(request, ct);

    [HttpPost("{templateId:guid}/activate")]
    public async Task<IActionResult> Activate(Guid templateId, CancellationToken ct) { await service.SetActiveAsync(templateId, true, ct); return NoContent(); }

    [HttpPost("{templateId:guid}/deactivate")]
    public async Task<IActionResult> Deactivate(Guid templateId, CancellationToken ct) { await service.SetActiveAsync(templateId, false, ct); return NoContent(); }

    /// <summary>Renders with sample data using the same resolution rules as real sends; reports missing placeholders.</summary>
    [HttpPost("preview")]
    public Task<RenderedContent> Preview(PreviewTemplateRequest request, CancellationToken ct) => service.PreviewAsync(request, ct);
}
