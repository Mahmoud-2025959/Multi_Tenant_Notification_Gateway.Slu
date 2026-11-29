using System.Collections.Concurrent;
using System.Threading.Channels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Multi_Tenant_Notification_Gateway.Auth;
using NotificationGateway.Application.Abstractions;

namespace Multi_Tenant_Notification_Gateway.Realtime;

/// <summary>One publish reaches the user's SignalR connections AND their open SSE streams.</summary>
public sealed class SignalRRealtimePublisher(IHubContext<NotificationHub> hub, RealtimeStreamBroker streams) : IRealtimePublisher
{
    public async Task PublishToUserAsync(Guid tenantId, string userId, RealtimeMessage message, CancellationToken ct)
    {
        streams.Publish(tenantId, userId, message);
        await hub.Clients.Group(NotificationHub.GroupFor(tenantId, userId)).SendAsync(RealtimeRoutes.NotificationEvent, message, ct);
    }
}
