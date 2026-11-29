using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Settings;

/// <summary>Secrets are NEVER part of this DTO: only their names, version and rotation time.</summary>
public sealed record ProviderConfigurationDto(
    Guid Id, bool IsShared, string ProviderKey, NotificationChannel Channel, string Name, JsonElement Settings,
    IReadOnlyList<string> SecretNames, int SecretVersion, DateTimeOffset SecretsUpdatedAt, string? SenderIdentity,
    bool IsActive, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    decimal? CostPerMessage = null, string? CostCurrency = null, decimal? EffectiveCostPerMessage = null, string? EffectiveCostCurrency = null,
    string? PriceSource = null);
