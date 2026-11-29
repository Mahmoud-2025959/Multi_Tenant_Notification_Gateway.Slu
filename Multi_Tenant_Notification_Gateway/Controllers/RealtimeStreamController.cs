using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Multi_Tenant_Notification_Gateway.Auth;
using Multi_Tenant_Notification_Gateway.Realtime;
using NotificationGateway.Application.Abstractions;
using NotificationGateway.Application.Common;
using NotificationGateway.Application.Inbox;

namespace Multi_Tenant_Notification_Gateway.Controllers;

/// <summary>
/// Server-Sent Events: the same pushes as the SignalR hub, over a plain HTTP response, for clients that cannot use
/// SignalR (curl, simple dashboards, server-to-server listeners). Browser EventSource cannot send headers, so the token
/// may also be passed as <c>?access_token=</c> on this path only.
/// <para>Events: <c>ready</c> (unread count), <c>notification</c> (RealtimeMessage, id = notification id),
/// and a keep-alive comment line (<see cref="RealtimeStreamOptions.KeepAliveSeconds"/>, 15 s by default) so proxies do not close an idle stream.</para>
/// </summary>
[ApiController]
[Route("api/me/notifications/stream")]
[Authorize(Policy = Policies.TenantMember)]
public sealed class RealtimeStreamController(
    RealtimeStreamBroker broker,
    UserPresence presence,
    ITenantContext tenant,
    InboxService inbox,
    IOptions<RealtimeStreamOptions> options,
    ILogger<RealtimeStreamController> logger) : ControllerBase
{
    public const string Path = "/api/me/notifications/stream";
    private TimeSpan KeepAlive => TimeSpan.FromSeconds(options.Value.KeepAliveSeconds);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    [HttpGet]
    public async Task Stream(CancellationToken ct)
    {
        var tenantId = tenant.RequireTenantId();
        var userId = tenant.UserId ?? throw new TenantAccessDeniedException("The token has no user id (sub).");
        var group = NotificationHub.GroupFor(tenantId, userId);

        Response.StatusCode = StatusCodes.Status200OK;
        Response.ContentType = "text/event-stream; charset=utf-8";
        Response.Headers.CacheControl = "no-cache, no-store";
        Response.Headers["X-Accel-Buffering"] = "no";   // nginx: do not buffer the stream
        HttpContext.Features.Get<IHttpResponseBodyFeature>()?.DisableBuffering();

        // Subscribe BEFORE reading the unread count, so nothing published in between is missed.
        using var subscription = broker.Subscribe(tenantId, userId);
        presence.Connected(group);
        logger.LogInformation("SSE stream opened for tenant {TenantId} user {UserId}", tenantId, userId);

        try
        {
            await Response.WriteAsync($"retry: {options.Value.ClientRetryMilliseconds}\n\n", ct);   // client reconnect delay
            await WriteEventAsync("ready", null, new { unread = await inbox.UnreadCountAsync(ct), keepAliveSeconds = (int)KeepAlive.TotalSeconds }, ct);

            while (!ct.IsCancellationRequested)
            {
                using var wait = CancellationTokenSource.CreateLinkedTokenSource(ct);
                wait.CancelAfter(KeepAlive);
                try
                {
                    if (!await subscription.Reader.WaitToReadAsync(wait.Token)) break;   // broker completed the stream
                    while (subscription.Reader.TryRead(out var message))
                        await WriteEventAsync("notification", message.NotificationId.ToString(), message, ct);
                }
                catch (OperationCanceledException) when (!ct.IsCancellationRequested)
                {
                    await Response.WriteAsync(": keep-alive\n\n", ct);
                    await Response.Body.FlushAsync(ct);
                }
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // Client disconnected: normal end of a stream.
        }
        finally
        {
            presence.Disconnected(group);
            logger.LogInformation("SSE stream closed for tenant {TenantId} user {UserId}", tenantId, userId);
        }
    }

    private async Task WriteEventAsync(string eventName, string? id, object payload, CancellationToken ct)
    {
        var data = JsonSerializer.Serialize(payload, Json);   // single line: JSON never contains raw newlines
        var frame = id is null ? $"event: {eventName}\ndata: {data}\n\n" : $"id: {id}\nevent: {eventName}\ndata: {data}\n\n";
        await Response.WriteAsync(frame, ct);
        await Response.Body.FlushAsync(ct);
    }
}
