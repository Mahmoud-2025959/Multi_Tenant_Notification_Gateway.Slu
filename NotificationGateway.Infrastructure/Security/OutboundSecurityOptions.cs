using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace NotificationGateway.Infrastructure.Security;

public sealed class OutboundSecurityOptions
{
    public const string SectionName = "OutboundSecurity";

    /// <summary>
    /// Allows loopback/private provider endpoints (e.g. smtp4dev on localhost). true only in Development.
    /// Production keeps it false: a tenant can never point a provider at internal infrastructure.
    /// </summary>
    public bool AllowPrivateNetworks { get; set; }
}
