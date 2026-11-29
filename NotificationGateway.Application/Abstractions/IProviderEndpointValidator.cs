using NotificationGateway.Application.Common;

namespace NotificationGateway.Application.Abstractions;

/// <summary>
/// SSRF protection for tenant-supplied provider endpoints (settings keys such as baseUrl, host, statusCallbackUrl).
/// Returns validation errors; empty means safe. Outbound provider HTTP clients ALSO re-check every resolved IP at
/// connect time, so DNS rebinding after validation cannot reach internal addresses.
/// </summary>
public interface IProviderEndpointValidator
{
    Task<IReadOnlyList<ValidationError>> ValidateAsync(System.Text.Json.JsonElement settings, CancellationToken cancellationToken);
}
