using NotificationGateway.Application.Common;
using System.Net;
using System.Text.Json;
using NotificationGateway.Application.Providers;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Infrastructure.Providers;

/// <summary>Common checks + HTTP status classification shared by adapters.</summary>
public abstract class ProviderBase : INotificationProvider
{
    public abstract string ProviderName { get; }
    public abstract NotificationChannel Channel { get; }
    public abstract ProviderDescriptor Descriptor { get; }

    public virtual IReadOnlyList<ValidationError> ValidateConfiguration(JsonElement settings, IReadOnlyDictionary<string, string> secrets)
    {
        var errors = new List<ValidationError>();
        foreach (var name in Descriptor.RequiredSettings)
        {
            if (settings.ValueKind != JsonValueKind.Object || !settings.TryGetProperty(name, out var v) ||
                v.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined || (v.ValueKind == JsonValueKind.String && string.IsNullOrWhiteSpace(v.GetString())))
                errors.Add(Invalid(AppMessages.Providers.SettingRequired, name));
        }
        foreach (var name in Descriptor.RequiredSecrets)
        {
            if (!secrets.TryGetValue(name, out var s) || string.IsNullOrWhiteSpace(s))
                errors.Add(Invalid(AppMessages.Providers.SecretRequired, name));
        }
        errors.AddRange(ValidateMore(settings, secrets));
        return errors;
    }

    protected virtual IEnumerable<ValidationError> ValidateMore(JsonElement settings, IReadOnlyDictionary<string, string> secrets) =>
        Array.Empty<ValidationError>();

    /// <summary>A configuration error (all adapter checks are reported under the "Configuration" field).</summary>
    protected static ValidationError Invalid(NotificationGateway.Domain.Common.CatalogMessage message, params object?[] arguments) =>
        ValidationError.Of(ValidationFields.Configuration, message, arguments);

    public abstract Task<NotificationResult> SendAsync(NotificationMessage message, CancellationToken cancellationToken);

    /// <summary>Public entry point for shared helpers (same rules as <see cref="ClassifyHttpFailure"/>).</summary>
    public static NotificationResult Classify(HttpStatusCode status, string body, bool badRequestMeansRecipient) =>
        ClassifyHttpFailure(status, body, badRequestMeansRecipient);

    /// <summary>Generic HTTP classification: 429/5xx retry elsewhere, 401/403 broken config, other 4xx bad request.</summary>
    protected static NotificationResult ClassifyHttpFailure(HttpStatusCode status, string body, bool badRequestMeansRecipient)
    {
        var code = (int)status;
        var text = body.Length > 500 ? body[..500] : body;
        return code switch
        {
            429 => NotificationResult.Transient(ProviderErrorCodes.RateLimited, text, code),
            >= 500 => NotificationResult.Transient(ProviderErrorCodes.ProviderUnavailable, text, code),
            401 or 403 => NotificationResult.ProviderFailure(ProviderErrorCodes.AuthFailed, text, code),
            >= 400 when badRequestMeansRecipient => NotificationResult.RecipientRejected(ProviderErrorCodes.Rejected, text, code),
            _ => NotificationResult.ProviderFailure(ProviderErrorCodes.UnexpectedStatus, text, code)
        };
    }

    protected static bool IsHttpsUrl(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps;
}
