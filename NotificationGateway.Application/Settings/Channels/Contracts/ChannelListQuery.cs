using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;

namespace NotificationGateway.Application.Settings;

/// <summary>GET channels filters. Search: channel name.</summary>
public sealed class ChannelListQuery : PageQuery
{
    public bool? IsEnabled { get; set; }
    public bool? IsConfigured { get; set; }
}
