using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Security;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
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
    public const string HttpClientName = "local-sms";
    public override string ProviderName => Key;
    public override NotificationChannel Channel => NotificationChannel.Sms;
    public override ProviderDescriptor Descriptor { get; } = new("Local SMS gateway (HTTP)",
        ProviderCapabilities.SenderIdentity, new[] { "url" }, Array.Empty<string>());

    protected override IEnumerable<string> ValidateMore(JsonElement settings, IReadOnlyDictionary<string, string> secrets)
    {
        if (ProviderHttp.StringSetting(settings, "url") is { } url && !Uri.TryCreate(url, UriKind.Absolute, out _))
            yield return "Setting 'url' must be an absolute URL.";
    }

    public override async Task<NotificationResult> SendAsync(NotificationMessage message, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(message.Address))
            return NotificationResult.RecipientRejected("no_phone", "Recipient has no phone number.");

        var cfg = message.Configuration;
        var unicode = SmsEncoding.RequiresUnicode(message.Body);
        var payload = new
        {
            to = message.Address,
            message = message.Body,
            sender = cfg.SenderIdentity ?? cfg.Setting("sender"),
            encoding = unicode ? "UCS2" : "GSM7",
            segments = SmsEncoding.Segments(message.Body),
            reference = message.IdempotencyKey
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, cfg.Setting("url"))
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };
        if (cfg.Secret("apiKey") is { } apiKey) request.Headers.TryAddWithoutValidation(cfg.Setting("apiKeyHeader") ?? "X-API-KEY", apiKey);

        var (response, body, failure) = await ProviderHttp.SendAsync(httpFactory, HttpClientName, request, ct);
        if (failure is not null) return failure;

        return response!.IsSuccessStatusCode
            ? NotificationResult.Accepted(ProviderHttp.JsonString(body, cfg.Setting("messageIdField") ?? "messageId"), (int)response.StatusCode)
            : ClassifyHttpFailure(response.StatusCode, body, badRequestMeansRecipient: true);
    }
}
