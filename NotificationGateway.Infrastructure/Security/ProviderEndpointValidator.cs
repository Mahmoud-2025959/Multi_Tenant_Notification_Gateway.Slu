using NotificationGateway.Application.Common;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using Microsoft.Extensions.Options;
using NotificationGateway.Application.Abstractions;

namespace NotificationGateway.Infrastructure.Security;

/// <summary>Validates every endpoint-like setting (keys ending in "url" or "host") when a configuration is saved.</summary>
public sealed class ProviderEndpointValidator(IOptions<OutboundSecurityOptions> options) : IProviderEndpointValidator
{
    /// <summary>Settings whose (lower-case) name ends with one of these are treated as endpoints.</summary>
    private const string UrlSuffix = "url";
    private const string HostSuffix = "host";

    private static ValidationError Invalid(NotificationGateway.Domain.Common.CatalogMessage message, params object?[] arguments) =>
        ValidationError.Of(ValidationFields.Settings, message, arguments);

    public async Task<IReadOnlyList<ValidationError>> ValidateAsync(JsonElement settings, CancellationToken ct)
    {
        var errors = new List<ValidationError>();
        if (settings.ValueKind != JsonValueKind.Object) return errors;

        foreach (var p in settings.EnumerateObject())
        {
            var key = p.Name.ToLowerInvariant();
            var isUrl = key.EndsWith(UrlSuffix, StringComparison.Ordinal);
            if (!isUrl && !key.EndsWith(HostSuffix, StringComparison.Ordinal)) continue;
            var value = p.Value.ValueKind == JsonValueKind.String ? p.Value.GetString() : null;
            if (string.IsNullOrWhiteSpace(value)) continue;

            string host;
            if (isUrl)
            {
                if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)) { errors.Add(Invalid(AppMessages.Providers.EndpointNotAbsolute, p.Name)); continue; }
                if (uri.Scheme != Uri.UriSchemeHttps && !options.Value.AllowPrivateNetworks) { errors.Add(Invalid(AppMessages.Providers.EndpointNotHttps, p.Name)); continue; }
                if (!string.IsNullOrEmpty(uri.UserInfo)) { errors.Add(Invalid(AppMessages.Providers.EndpointHasCredentials, p.Name)); continue; }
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
                errors.Add(Invalid(AppMessages.Providers.EndpointUnresolvable, p.Name, host));
                continue;
            }

            if (addresses.Length == 0 || addresses.Any(IpRules.IsPrivateOrReserved))
                errors.Add(Invalid(AppMessages.Providers.EndpointPrivate, p.Name, host));
        }
        return errors;
    }
}
