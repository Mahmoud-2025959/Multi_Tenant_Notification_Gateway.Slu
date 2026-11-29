using NotificationGateway.Application.Common;
using System.Text.Json;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Providers;

/// <summary>
/// Adapter contract for one provider PRODUCT (SMTP, SendGrid, Twilio SMS, ...).
///
/// Adapters are stateless singletons: everything tenant-specific (settings, decrypted secrets, sender identity)
/// arrives in <see cref="NotificationMessage.Configuration"/> for that one call. That is how tenant A can use
/// SendGrid while tenant B uses SMTP through the same engine, and why an adapter can never "remember" another
/// tenant's credentials.
///
/// Adding a provider = implement this interface + register it in DI. The orchestrator, router and dispatcher
/// never change (no switch statements; resolution is a dictionary lookup by <see cref="ProviderName"/>).
/// </summary>
public interface INotificationProvider
{
    /// <summary>Stable key, e.g. "sendgrid". Matches NotificationProvider.Key and TenantProviderConfiguration.ProviderKey.</summary>
    string ProviderName { get; }

    NotificationChannel Channel { get; }

    ProviderDescriptor Descriptor { get; }

    /// <summary>Validates a tenant's settings/secrets BEFORE they are saved (required fields, formats, SSRF-safe hosts).</summary>
    IReadOnlyList<ValidationError> ValidateConfiguration(JsonElement settings, IReadOnlyDictionary<string, string> secrets);

    /// <summary>
    /// Sends one message. MUST NOT throw for expected provider errors: classify them into <see cref="NotificationResult"/>.
    /// MUST honour <paramref name="cancellationToken"/> (the dispatcher uses it to enforce the per-call timeout).
    /// </summary>
    Task<NotificationResult> SendAsync(NotificationMessage message, CancellationToken cancellationToken);
}
