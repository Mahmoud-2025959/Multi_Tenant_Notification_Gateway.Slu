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
[Route(RealtimeRoutes.StreamRoute)]
[Authorize(Policy = Policies.TenantMember)]
public sealed class RealtimeStreamController(
    RealtimeStreamBroker broker,
    UserPresence presence,
    ITenantContext tenant,
    InboxService inbox,
    IOptions<RealtimeStreamOptions> options,
    ILogger<RealtimeStreamController> logger) : ControllerBase
{
    public const string Path = RealtimeRoutes.Stream;

    /// <summary>Server-Sent Events wire format.</summary>
    private static class Sse
    {
        public const string ContentType = "text/event-stream; charset=utf-8";
        public const string NoCache = "no-cache, no-store";
        public const string RetryFormat = "retry: {0}\n\n";
        public const string KeepAliveComment = ": keep-alive\n\n";
        public const string EventFormat = "event: {0}\ndata: {1}\n\n";
        public const string EventWithIdFormat = "id: {2}\nevent: {0}\ndata: {1}\n\n";
        public const string ReadyEvent = "ready";
        public const string DisableProxyBuffering = "no";
    }
    private TimeSpan KeepAlive => TimeSpan.FromSeconds(options.Value.KeepAliveSeconds);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    [HttpGet]
    public async Task Stream(CancellationToken ct)
    {
        var tenantId = tenant.RequireTenantId();
        var userId = tenant.UserId ?? throw new TenantAccessDeniedException(AppMessages.Access.NoUserId);
        var group = NotificationHub.GroupFor(tenantId, userId);

        Response.StatusCode = StatusCodes.Status200OK;
        Response.ContentType = Sse.ContentType;
        Response.Headers.CacheControl = Sse.NoCache;
        Response.Headers[HttpHeaderNames.AccelBuffering] = Sse.DisableProxyBuffering;   // nginx: do not buffer the stream
        HttpContext.Features.Get<IHttpResponseBodyFeature>()?.DisableBuffering();

        // Subscribe BEFORE reading the unread count, so nothing published in between is missed.
        using var subscription = broker.Subscribe(tenantId, userId);
        presence.Connected(group);
        logger.LogInformation("SSE stream opened for tenant {TenantId} user {UserId}", tenantId, userId);

        try
        {
            await Response.WriteAsync(string.Format(Sse.RetryFormat, options.Value.ClientRetryMilliseconds), ct);   // client reconnect delay
            await WriteEventAsync(Sse.ReadyEvent, null, new { unread = await inbox.UnreadCountAsync(ct), keepAliveSeconds = (int)KeepAlive.TotalSeconds }, ct);

            while (!ct.IsCancellationRequested)
            {
                using var wait = CancellationTokenSource.CreateLinkedTokenSource(ct);
                wait.CancelAfter(KeepAlive);
                try
                {
                    if (!await subscription.Reader.WaitToReadAsync(wait.Token)) break;   // broker completed the stream
                    while (subscription.Reader.TryRead(out var message))
                        await WriteEventAsync(RealtimeRoutes.NotificationEvent, message.NotificationId.ToString(), message, ct);
                }
                catch (OperationCanceledException) when (!ct.IsCancellationRequested)
                {
                    await Response.WriteAsync(Sse.KeepAliveComment, ct);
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
        var frame = string.Format(id is null ? Sse.EventFormat : Sse.EventWithIdFormat, eventName, data, id);
        await Response.WriteAsync(frame, ct);
        await Response.Body.FlushAsync(ct);
    }
}
