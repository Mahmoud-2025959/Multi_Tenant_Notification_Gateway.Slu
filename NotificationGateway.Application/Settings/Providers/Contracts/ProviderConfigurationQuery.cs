using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Settings;

/// <summary>GET providers (configurations) filters. Search: name, provider key, sender identity.</summary>
public sealed class ProviderConfigurationQuery : PageQuery
{
    public NotificationChannel? Channel { get; set; }
    public string? ProviderKey { get; set; }
    public bool? IsActive { get; set; }
    public bool? IsShared { get; set; }
}
