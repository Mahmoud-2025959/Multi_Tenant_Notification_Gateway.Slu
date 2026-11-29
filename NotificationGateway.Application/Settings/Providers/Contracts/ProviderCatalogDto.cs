using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Settings;

public sealed record ProviderCatalogDto(
    string Key, NotificationChannel Channel, string DisplayName, ProviderCapabilities Capabilities, bool IsEnabled,
    IReadOnlyList<string> RequiredSettings, IReadOnlyList<string> RequiredSecrets, decimal? EstimatedCostPerMessage, string? CostCurrency);
