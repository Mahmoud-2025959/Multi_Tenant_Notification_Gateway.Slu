using System.Collections.Concurrent;
using System.Threading.Channels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Multi_Tenant_Notification_Gateway.Auth;
using NotificationGateway.Application.Abstractions;

namespace Multi_Tenant_Notification_Gateway.Realtime;

/// <summary>
/// Clients connect to /hubs/notifications with their JWT. Each connection joins exactly one group derived from the
/// token (tenant + user), so the server can never push a message to another tenant's user by mistake.
/// Client method: "notification" (RealtimeMessage).
/// </summary>
[Authorize]
public sealed class NotificationHub(UserPresence presence, ILogger<NotificationHub> logger) : Hub
{
    private const string GroupItem = "ng.group";

    /// <summary>"t:{tenant}:u:{user}": one group per tenant + user, so a push can never reach another tenant's user.</summary>
    private const string GroupFormat = "t:{0:N}:u:{1}";

    public static string GroupFor(Guid tenantId, string userId) => string.Format(GroupFormat, tenantId, userId);

    public override async Task OnConnectedAsync()
    {
        var tenant = Context.User?.FindFirst(GatewayClaims.TenantId)?.Value;
        var user = Context.User?.FindFirst(GatewayClaims.Subject)?.Value;
        if (!Guid.TryParse(tenant, out var tenantId) || string.IsNullOrEmpty(user))
        {
            logger.LogWarning("SignalR connection {ConnectionId} rejected: token has no tenant_id or sub", Context.ConnectionId);
            Context.Abort();
            return;
        }

        var group = GroupFor(tenantId, user);
        // Remember the group on the connection: OnDisconnected must not trust claims that may be gone by then.
        Context.Items[GroupItem] = group;
        await Groups.AddToGroupAsync(Context.ConnectionId, group);
        var open = presence.Connected(group);
        logger.LogInformation("SignalR connected {ConnectionId} tenant {TenantId} user {UserId} ({Open} open connection(s))",
            Context.ConnectionId, tenantId, user, open);
        await base.OnConnectedAsync();
    }

    /// <summary>
    /// Runs for every way a connection ends: client closed, network dropped, server shutdown, or Abort() above.
    /// Leaves the group explicitly (also covers a group change on reconnect) and keeps the presence count right.
    /// </summary>
    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (Context.Items.TryGetValue(GroupItem, out var value) && value is string group)
        {
            try
            {
                await Groups.RemoveFromGroupAsync(Context.ConnectionId, group);
            }
            catch (Exception ex)
            {
                // The connection is already gone; SignalR drops its group membership anyway.
                logger.LogDebug(ex, "Removing {ConnectionId} from {Group} failed", Context.ConnectionId, group);
            }

            var open = presence.Disconnected(group);
            if (exception is null)
                logger.LogInformation("SignalR disconnected {ConnectionId} ({Open} open connection(s) left for the user)", Context.ConnectionId, open);
            else
                logger.LogWarning(exception, "SignalR connection {ConnectionId} dropped ({Open} open connection(s) left for the user)", Context.ConnectionId, open);
        }

        await base.OnDisconnectedAsync(exception);
    }
}
