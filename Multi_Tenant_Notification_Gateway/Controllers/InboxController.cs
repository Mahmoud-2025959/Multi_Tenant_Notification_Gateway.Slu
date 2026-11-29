using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Multi_Tenant_Notification_Gateway.Auth;
using NotificationGateway.Application.Common;
using NotificationGateway.Application.Inbox;

namespace Multi_Tenant_Notification_Gateway.Controllers;

/// <summary>The calling user's in-app inbox.</summary>
[ApiController]
[Route("api/me/inbox")]
[Authorize(Policy = Policies.TenantMember)]
public sealed class InboxController(InboxService service) : ControllerBase
{
    /// <summary>?search=(title/body/type)&amp;unreadOnly=&amp;isRead=&amp;notificationType=&amp;from=&amp;to=&amp;page=&amp;pageSize=&amp;sortBy=createdAt|isRead|notificationType</summary>
    [HttpGet]
    public Task<PagedResult<InboxItemDto>> List([FromQuery] InboxQuery query, CancellationToken ct) => service.ListAsync(query, ct);

    [HttpGet("unread-count")]
    public async Task<IActionResult> UnreadCount(CancellationToken ct) => Ok(new { count = await service.UnreadCountAsync(ct) });

    [HttpPost("{id:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken ct) { await service.MarkReadAsync(id, ct); return NoContent(); }

    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllRead(CancellationToken ct) => Ok(new { marked = await service.MarkAllReadAsync(ct) });
}
