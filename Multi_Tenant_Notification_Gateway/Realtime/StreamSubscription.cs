using System.Collections.Concurrent;
using System.Threading.Channels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Multi_Tenant_Notification_Gateway.Auth;
using NotificationGateway.Application.Abstractions;

namespace Multi_Tenant_Notification_Gateway.Realtime;

public sealed class StreamSubscription(ChannelReader<RealtimeMessage> reader, Action unsubscribe) : IDisposable
{
    private int _disposed;
    public ChannelReader<RealtimeMessage> Reader { get; } = reader;

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 0) unsubscribe();
    }
}
