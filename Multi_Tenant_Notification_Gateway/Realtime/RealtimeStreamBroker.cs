using System.Collections.Concurrent;
using System.Threading.Channels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Multi_Tenant_Notification_Gateway.Auth;
using NotificationGateway.Application.Abstractions;

namespace Multi_Tenant_Notification_Gateway.Realtime;

/// <summary>
/// In-process fan-out for the Server-Sent Events stream (GET /api/me/notifications/stream). Each open stream gets a small
/// bounded queue; a slow client loses its oldest pending items instead of slowing the dispatcher down.
/// </summary>
public sealed class RealtimeStreamBroker
{
    private readonly ConcurrentDictionary<string, ConcurrentDictionary<Guid, Channel<RealtimeMessage>>> _streams = new();

    public StreamSubscription Subscribe(Guid tenantId, string userId)
    {
        var group = NotificationHub.GroupFor(tenantId, userId);
        var channel = Channel.CreateBounded<RealtimeMessage>(new BoundedChannelOptions(100)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true
        });
        var id = Guid.NewGuid();
        _streams.GetOrAdd(group, _ => new ConcurrentDictionary<Guid, Channel<RealtimeMessage>>())[id] = channel;
        return new StreamSubscription(channel.Reader, () => Remove(group, id, channel));
    }

    public void Publish(Guid tenantId, string userId, RealtimeMessage message)
    {
        if (!_streams.TryGetValue(NotificationHub.GroupFor(tenantId, userId), out var subscribers)) return;
        foreach (var channel in subscribers.Values) channel.Writer.TryWrite(message);
    }

    private void Remove(string group, Guid id, Channel<RealtimeMessage> channel)
    {
        channel.Writer.TryComplete();
        if (_streams.TryGetValue(group, out var subscribers))
        {
            subscribers.TryRemove(id, out _);
            if (subscribers.IsEmpty) _streams.TryRemove(new KeyValuePair<string, ConcurrentDictionary<Guid, Channel<RealtimeMessage>>>(group, subscribers));
        }
    }
}
