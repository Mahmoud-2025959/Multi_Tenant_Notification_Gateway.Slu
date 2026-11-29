using System.Net.Mime;
using System.Text;
using System.Text.Json;
using NotificationGateway.Application.Common;
using NotificationGateway.Application.Providers;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Infrastructure.Providers;

/// <summary>
/// Generic local (Egyptian) SMS gateway over HTTPS JSON — the adapter ported from the Attendance System.
/// Settings: url (required), sender (or SenderIdentity), apiKeyHeader (default X-API-KEY), messageIdField (default "messageId").
/// Secrets: apiKey (optional). Encoding is chosen automatically: GSM-7 for Latin text, UCS-2 for Arabic.
/// No delivery receipts: the best status this provider can reach is Sent.
/// </summary>
public sealed class LocalSmsGatewayProvider(IHttpClientFactory httpFactory) : ProviderBase
{
    public const string Key = "local-sms";
    public const string DisplayName = "Local SMS gateway (HTTP)";
    public const string HttpClientName = "local-sms";

    /// <summary>Settings specific to this adapter.</summary>
    public static class Settings
    {
        public const string Sender = "sender";
        public const string ApiKeyHeader = "apiKeyHeader";
        public const string MessageIdField = "messageIdField";
    }

    public const string DefaultApiKeyHeader = "X-API-KEY";
    public const string DefaultMessageIdField = "messageId";
    public const string Ucs2Encoding = "UCS2";
    public const string Gsm7Encoding = "GSM7";

    public override string ProviderName => Key;
    public override NotificationChannel Channel => NotificationChannel.Sms;
    public override ProviderDescriptor Descriptor { get; } = new(DisplayName,
        ProviderCapabilities.SenderIdentity, new[] { ProviderSettingNames.Url }, Array.Empty<string>());

    protected override IEnumerable<ValidationError> ValidateMore(JsonElement settings, IReadOnlyDictionary<string, string> secrets)
    {
        if (ProviderHttp.StringSetting(settings, ProviderSettingNames.Url) is { } url && !Uri.TryCreate(url, UriKind.Absolute, out _))
            yield return Invalid(AppMessages.Providers.SettingMustBeUrl, ProviderSettingNames.Url);
    }

    public override async Task<NotificationResult> SendAsync(NotificationMessage message, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(message.Address))
            return NotificationResult.RecipientRejected(ProviderMessages.NoPhone);

        var cfg = message.Configuration;
        var unicode = SmsEncoding.RequiresUnicode(message.Body);
        var payload = new
        {
            to = message.Address,
            message = message.Body,
            sender = cfg.SenderIdentity ?? cfg.Setting(Settings.Sender),
            encoding = unicode ? Ucs2Encoding : Gsm7Encoding,
            segments = SmsEncoding.Segments(message.Body),
            reference = message.IdempotencyKey
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, cfg.Setting(ProviderSettingNames.Url))
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, MediaTypeNames.Application.Json)
        };
        if (cfg.Secret(ProviderSecretNames.ApiKey) is { } apiKey)
            request.Headers.TryAddWithoutValidation(cfg.Setting(Settings.ApiKeyHeader) ?? DefaultApiKeyHeader, apiKey);

        var (response, body, failure) = await ProviderHttp.SendAsync(httpFactory, HttpClientName, request, ct);
        if (failure is not null) return failure;

        return response!.IsSuccessStatusCode
            ? NotificationResult.Accepted(ProviderHttp.JsonString(body, cfg.Setting(Settings.MessageIdField) ?? DefaultMessageIdField), (int)response.StatusCode)
            : ClassifyHttpFailure(response.StatusCode, body, badRequestMeansRecipient: true);
    }
}
