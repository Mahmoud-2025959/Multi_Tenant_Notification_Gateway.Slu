using System.Text.Json;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Providers;

public sealed record ProviderDescriptor(
    string DisplayName,
    ProviderCapabilities Capabilities,
    IReadOnlyList<string> RequiredSettings,
    IReadOnlyList<string> RequiredSecrets)
{
    public bool Supports(ProviderCapabilities capability) => (Capabilities & capability) == capability;
}
