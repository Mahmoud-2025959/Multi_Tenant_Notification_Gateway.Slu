using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Multi_Tenant_Notification_Gateway.Localization;

namespace Multi_Tenant_Notification_Gateway.Controllers;

/// <summary>
/// Display labels for the enum values the API returns (statuses, channels, priorities ...), in Arabic or English.
/// The API itself always returns the stable English enum names; clients map them to labels with this endpoint.
/// GET /api/meta/labels?lang=ar
/// </summary>
[ApiController]
[Route("api/meta")]
[AllowAnonymous]
public sealed class MetaController(IApiMessageLocalizer messages) : ControllerBase
{
    [HttpGet("labels")]
    public IActionResult Labels() => Ok(new { language = messages.Language, labels = messages.Labels() });
}
