using System.Collections.Concurrent;
using System.Threading.Channels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Multi_Tenant_Notification_Gateway.Auth;

namespace Multi_Tenant_Notification_Gateway.Realtime;

/// <summary>
/// Open real-time connections (SignalR + SSE) per tenant user on THIS instance. Used for logging and diagnostics;
/// delivery does not depend on it (a user who is offline still gets the In-App copy).
/// </summary>
public sealed class UserPresence
{
    private readonly ConcurrentDictionary<string, int> _connections = new();

    public int Connected(string group) => _connections.AddOrUpdate(group, 1, (_, n) => n + 1);

    public int Disconnected(string group)
    {
        while (true)
        {
            if (!_connections.TryGetValue(group, out var n)) return 0;
            if (n <= 1)
            {
                if (_connections.TryRemove(new KeyValuePair<string, int>(group, n))) return 0;
            }
            else if (_connections.TryUpdate(group, n - 1, n)) return n - 1;
        }
    }

    public int OpenConnections(Guid tenantId, string userId) =>
        _connections.TryGetValue(NotificationHub.GroupFor(tenantId, userId), out var n) ? n : 0;
}
