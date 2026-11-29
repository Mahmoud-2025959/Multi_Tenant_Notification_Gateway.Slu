using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Multi_Tenant_Notification_Gateway.Auth;
using Multi_Tenant_Notification_Gateway.Middleware;
using NotificationGateway.Application.Abstractions;
using NotificationGateway.Application.Common;
using NotificationGateway.Application.Settings;
using NotificationGateway.Application.Notifications;

namespace Multi_Tenant_Notification_Gateway.Controllers;

/// <summary>
/// Central Notification API (spec §5.A). Business modules send here without knowing any provider.
/// </summary>
[ApiController]
public sealed class NotificationsController(
    NotificationOrchestrator orchestrator,
    NotificationQueryService queries,
    TenantDirectory tenants,
    ITenantContext tenantContext) : ControllerBase
{
    /// <summary>
    /// Validates tenant + request, resolves routing and templates, queues one delivery per (recipient, channel) and
    /// returns 202 with a tracking id. "tenantId" in the body is optional and must match the authenticated tenant.
    /// Idempotency-Key header (or body field): the same key returns the original result instead of sending again.
    /// </summary>
    [HttpPost("api/notifications/send")]
    [HttpPost("api/notifications")]
    [Authorize(Policy = Policies.Sender)]
    [EnableRateLimiting(RateLimitSetup.TenantSendPolicy)]
    public async Task<ActionResult<SendNotificationResponse>> Send(
        SendNotificationRequest request,
        [FromHeader(Name = HttpHeaderNames.IdempotencyKey)] string? idempotencyKey,
        CancellationToken ct)
    {
        await tenants.EnsureIsCurrentAsync(request.TenantId, tenantContext, ct);
        if (!string.IsNullOrWhiteSpace(idempotencyKey) && !string.IsNullOrWhiteSpace(request.IdempotencyKey) && idempotencyKey != request.IdempotencyKey)
            throw RequestValidationException.For(ValidationFields.IdempotencyKey, AppMessages.Idempotency.HeaderBodyMismatch);

        var response = await orchestrator.SendAsync(request with { IdempotencyKey = request.IdempotencyKey ?? idempotencyKey }, ct);
        if (response.Replayed) Response.Headers[HttpHeaderNames.IdempotentReplayed] = bool.TrueString.ToLowerInvariant();
        return AcceptedAtAction(nameof(Get), new { id = response.NotificationId }, response);
    }

    /// <summary>Tracking: every delivery with its status and every provider attempt.</summary>
    [HttpGet("api/notifications/{id:guid}")]
    [Authorize(Policy = Policies.Sender)]
    public Task<NotificationDetailDto> Get(Guid id, CancellationToken ct) => queries.GetAsync(id, ct);

    /// <summary>
    /// Notification history. ?search=(type/template/correlation/idempotency key/requested by/recipient)&amp;notificationType=
    /// &amp;templateCode=&amp;status=&amp;channel=&amp;providerKey=&amp;priority=&amp;recipientUserId=&amp;correlationId=&amp;from=&amp;to=
    /// &amp;page=&amp;pageSize=&amp;sortBy=createdAt|priority|notificationType|templateCode&amp;sortDir=asc|desc
    /// </summary>
    [HttpGet("api/notifications")]
    [HttpGet("api/tenants/{tenantId}/notifications")]
    [Authorize(Policy = Policies.Sender)]
    public Task<PagedResult<NotificationListItemDto>> History([FromQuery] NotificationQuery query, CancellationToken ct) => queries.ListAsync(query, ct);

    /// <summary>Cancels deliveries that were not handed to a provider yet.</summary>
    [HttpPost("api/notifications/{id:guid}/cancel")]
    [Authorize(Policy = Policies.Sender)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct) => Ok(new { cancelled = await orchestrator.CancelAsync(id, ct) });

    /// <summary>
    /// Dead-lettered, failed and uncertain deliveries. ?search=(recipient/provider/message id/error)&amp;status=&amp;channel=
    /// &amp;providerKey=&amp;from=&amp;to=&amp;page=&amp;pageSize=&amp;sortBy=updatedAt|createdAt|attemptCount|channel
    /// </summary>
    [HttpGet("api/tenants/{tenantId}/dead-letters")]
    [Authorize(Policy = Policies.TenantAdmin)]
    public Task<PagedResult<DeliveryDetailDto>> DeadLetters([FromQuery] ProblemDeliveryQuery query, CancellationToken ct) =>
        queries.ListProblemDeliveriesAsync(query, ct);

    /// <summary>Replays a dead-lettered/failed/uncertain delivery (fresh attempt budget).</summary>
    [HttpPost("api/tenants/{tenantId}/dead-letters/{deliveryId:guid}/requeue")]
    [Authorize(Policy = Policies.TenantAdmin)]
    public async Task<IActionResult> Requeue(Guid deliveryId, CancellationToken ct)
    {
        await orchestrator.RequeueAsync(deliveryId, ct);
        return Accepted();
    }
}
