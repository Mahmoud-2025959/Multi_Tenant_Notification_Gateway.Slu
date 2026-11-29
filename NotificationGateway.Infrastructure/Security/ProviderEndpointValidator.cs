using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using Microsoft.Extensions.Options;
using NotificationGateway.Application.Abstractions;

namespace NotificationGateway.Infrastructure.Security;

/// <summary>Validates every endpoint-like setting (keys ending in "url" or "host") when a configuration is saved.</summary>
public sealed class ProviderEndpointValidator(IOptions<OutboundSecurityOptions> options) : IProviderEndpointValidator
{
    public async Task<IReadOnlyList<string>> ValidateAsync(JsonElement settings, CancellationToken ct)
    {
        var errors = new List<string>();
        if (settings.ValueKind != JsonValueKind.Object) return errors;

        foreach (var p in settings.EnumerateObject())
        {
            var key = p.Name.ToLowerInvariant();
            var isUrl = key.EndsWith("url");
            if (!isUrl && !key.EndsWith("host")) continue;
            var value = p.Value.ValueKind == JsonValueKind.String ? p.Value.GetString() : null;
            if (string.IsNullOrWhiteSpace(value)) continue;

            string host;
            if (isUrl)
            {
                if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)) { errors.Add($"'{p.Name}' is not an absolute URL."); continue; }
                if (uri.Scheme != Uri.UriSchemeHttps && !options.Value.AllowPrivateNetworks) { errors.Add($"'{p.Name}' must use https."); continue; }
                if (!string.IsNullOrEmpty(uri.UserInfo)) { errors.Add($"'{p.Name}' must not contain credentials."); continue; }
                host = uri.Host;
            }
            else host = value.Trim();

            if (options.Value.AllowPrivateNetworks) continue;

            IPAddress[] addresses;
            try
            {
                addresses = IPAddress.TryParse(host, out var literal) ? new[] { literal } : await Dns.GetHostAddressesAsync(host, ct);
            }
            catch (SocketException)
            {
                errors.Add($"'{p.Name}': host '{host}' cannot be resolved.");
                continue;
            }

            if (addresses.Length == 0 || addresses.Any(IpRules.IsPrivateOrReserved))
                errors.Add($"'{p.Name}': host '{host}' resolves to a private or reserved address, which is not allowed.");
        }
        return errors;
    }
}
