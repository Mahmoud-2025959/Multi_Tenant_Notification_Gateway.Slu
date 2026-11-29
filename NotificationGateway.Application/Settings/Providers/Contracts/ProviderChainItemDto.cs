using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;

namespace NotificationGateway.Application.Settings;

public sealed record ProviderChainItemDto(int Order, Guid ProviderConfigurationId, string ProviderKey, string Name, bool IsShared, bool IsActive);
