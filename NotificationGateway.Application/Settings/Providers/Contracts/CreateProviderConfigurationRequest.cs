using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;

namespace NotificationGateway.Application.Settings;

/// <summary>
/// CostPerMessage/CostCurrency: optional negotiated price of this account. Leave empty to bill at the catalog list price.
/// </summary>
public sealed record CreateProviderConfigurationRequest(
    string ProviderKey, string Name, JsonElement? Settings, Dictionary<string, string>? Secrets, string? SenderIdentity, bool Shared = false,
    decimal? CostPerMessage = null, string? CostCurrency = null);
