using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace NotificationGateway.Infrastructure.Security;

/// <summary>
/// Primary handler for provider HttpClients: resolves DNS itself and refuses to connect to private/reserved IPs.
/// This closes the DNS-rebinding gap (a host that resolved to a public IP at save time and to 10.x at send time).
/// </summary>
public static class SsrfSafeHandler
{
    public static SocketsHttpHandler Create(bool allowPrivateNetworks) => new()
    {
        PooledConnectionLifetime = TimeSpan.FromMinutes(5),
        AllowAutoRedirect = false,   // a redirect to an internal URL would bypass the check
        ConnectCallback = async (context, ct) =>
        {
            var addresses = await Dns.GetHostAddressesAsync(context.DnsEndPoint.Host, ct);
            var allowed = allowPrivateNetworks ? addresses : addresses.Where(a => !IpRules.IsPrivateOrReserved(a)).ToArray();
            if (allowed.Length == 0)
                throw new HttpRequestException($"Blocked outbound connection to '{context.DnsEndPoint.Host}' (private or reserved address).",
                    new SocketException((int)SocketError.AccessDenied));   // nothing was sent: adapters treat it as a connect failure

            var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
            try
            {
                await socket.ConnectAsync(allowed, context.DnsEndPoint.Port, ct);
                return new NetworkStream(socket, ownsSocket: true);
            }
            catch
            {
                socket.Dispose();
                throw;
            }
        }
    };
}
