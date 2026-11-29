using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Multi_Tenant_Notification_Gateway.Auth;
using NotificationGateway.Application.Common;
using NotificationGateway.Application.Settings;

namespace Multi_Tenant_Notification_Gateway.Controllers;

/// <summary>Provider catalog (what the gateway CAN use). Read for tenant admins, write for the platform.</summary>
[ApiController]
[Route("api/providers")]
public sealed class ProviderCatalogController(ProviderConfigurationService service) : ControllerBase
{
    /// <summary>?search=(key/name)&amp;channel=&amp;isEnabled=&amp;capability=&amp;page=&amp;pageSize=&amp;sortBy=key|channel|displayName|cost</summary>
    [HttpGet]
    [Authorize(Policy = Policies.TenantAdmin)]
    public Task<PagedResult<ProviderCatalogDto>> List([FromQuery] ProviderCatalogQuery query, CancellationToken ct) => service.CatalogAsync(query, ct);

    [HttpPut("{key}")]
    [Authorize(Policy = Policies.SystemAdmin)]
    public async Task<IActionResult> Update(string key, UpdateCatalogEntryRequest request, CancellationToken ct)
    {
        await service.UpdateCatalogEntryAsync(key, request, ct);
        return NoContent();
    }

    /// <summary>After adding a new master key and switching ActiveKeyId: re-encrypt all envelopes with it.</summary>
    [HttpPost("re-encrypt-secrets")]
    [Authorize(Policy = Policies.SystemAdmin)]
    public async Task<IActionResult> ReEncrypt(CancellationToken ct) => Ok(new { reEncrypted = await service.ReEncryptAllAsync(ct) });
}
