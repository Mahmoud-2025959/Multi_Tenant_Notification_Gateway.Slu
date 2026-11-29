using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Multi_Tenant_Notification_Gateway.Auth;
using NotificationGateway.Application.Settings;

namespace Multi_Tenant_Notification_Gateway.Controllers;

/// <summary>The calling user's own preferences (spec §5.G).</summary>
[ApiController]
[Route("api/me/preferences")]
[Authorize(Policy = Policies.TenantMember)]
public sealed class PreferencesController(UserPreferenceService service) : ControllerBase
{
    [HttpGet]
    public Task<UserPreferenceDto> Get(CancellationToken ct) => service.GetMineAsync(ct);

    [HttpPut]
    public Task<UserPreferenceDto> Update(UpdateUserPreferenceRequest request, CancellationToken ct) => service.UpdateMineAsync(request, ct);
}
