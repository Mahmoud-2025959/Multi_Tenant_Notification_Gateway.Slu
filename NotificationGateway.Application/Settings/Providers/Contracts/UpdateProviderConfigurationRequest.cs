using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;

namespace NotificationGateway.Application.Settings;

/// <summary>Full replace (PUT): an empty CostPerMessage removes the account price and falls back to the catalog price.</summary>
public sealed record UpdateProviderConfigurationRequest(string Name, JsonElement? Settings, string? SenderIdentity, bool IsActive,
    decimal? CostPerMessage = null, string? CostCurrency = null);
