using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Settings;

/// <summary>GET /api/providers filters. Search: key, display name.</summary>
public sealed class ProviderCatalogQuery : PageQuery
{
    public NotificationChannel? Channel { get; set; }
    public bool? IsEnabled { get; set; }
    public ProviderCapabilities? Capability { get; set; }
}
