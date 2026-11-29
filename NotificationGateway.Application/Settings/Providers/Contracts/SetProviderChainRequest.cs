using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;

namespace NotificationGateway.Application.Settings;

public sealed record SetProviderChainRequest(IReadOnlyList<Guid> ProviderConfigurationIds);
