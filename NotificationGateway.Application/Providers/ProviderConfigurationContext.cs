using System.Text.Json;

namespace NotificationGateway.Application.Providers;

/// <summary>Per-call, decrypted view of a TenantProviderConfiguration. Lives only for the duration of one SendAsync.</summary>
public sealed record ProviderConfigurationContext(
    Guid ConfigurationId,
    Guid? OwnerTenantId,
    JsonElement Settings,
    IReadOnlyDictionary<string, string> Secrets,
    string? SenderIdentity)
{
    public string? Setting(string name) =>
        Settings.ValueKind == JsonValueKind.Object && Settings.TryGetProperty(name, out var v) && v.ValueKind != JsonValueKind.Null
            ? v.ToString()
            : null;

    public string? Secret(string name) => Secrets.TryGetValue(name, out var v) ? v : null;

    /// <summary>Never print secrets, even by accident.</summary>
    public override string ToString() => $"ProviderConfiguration {{ Id = {ConfigurationId}, Secrets = *** }}";
}
