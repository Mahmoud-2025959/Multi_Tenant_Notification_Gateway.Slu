using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using NotificationGateway.Application.Webhooks;

namespace NotificationGateway.Infrastructure.Providers;

/// <summary>
/// Twilio status callback (application/x-www-form-urlencoded).
/// X-Twilio-Signature = base64(HMAC-SHA1(authToken, fullUrl + concat(sorted(key + value)))).
/// The webhook's signing secret is the Twilio auth token. Used for twilio-sms and twilio-whatsapp (same callback format).
/// </summary>
public sealed class TwilioWebhookHandler(string providerName = TwilioSmsProvider.Key) : IProviderWebhookHandler
{
    public const string SignatureHeader = "X-Twilio-Signature";

    /// <summary>Form fields of a Twilio status callback.</summary>
    private static class Fields
    {
        public const string MessageSid = "MessageSid";
        public const string MessageStatus = "MessageStatus";
        public const string ErrorCode = "ErrorCode";
    }

    /// <summary>Values of MessageStatus.</summary>
    private static class Statuses
    {
        public const string Delivered = "delivered";
        public const string Undelivered = "undelivered";
        public const string Failed = "failed";
    }

    private const string EventIdFormat = "{0}:{1}";
    private const string ReasonFormat = "Twilio error {0}";

    public string ProviderName => providerName;

    public bool Verify(WebhookRequest request, string signingSecret)
    {
        var header = request.Header(SignatureHeader);
        if (string.IsNullOrWhiteSpace(header)) return false;

        var data = new StringBuilder(request.Url);
        foreach (var kv in request.Form.OrderBy(k => k.Key, StringComparer.Ordinal)) data.Append(kv.Key).Append(kv.Value);
#pragma warning disable CA5350 // Twilio mandates HMAC-SHA1 for this signature.
        var expected = HMACSHA1.HashData(Encoding.UTF8.GetBytes(signingSecret), Encoding.UTF8.GetBytes(data.ToString()));
#pragma warning restore CA5350
        try { return CryptographicOperations.FixedTimeEquals(expected, Convert.FromBase64String(header)); }
        catch (FormatException) { return false; }
    }

    public IReadOnlyList<ProviderReceipt> Parse(WebhookRequest request)
    {
        if (!request.Form.TryGetValue(Fields.MessageSid, out var sid) || !request.Form.TryGetValue(Fields.MessageStatus, out var status))
            return Array.Empty<ProviderReceipt>();

        var mapped = status switch
        {
            Statuses.Delivered => ReceiptStatus.Delivered,
            Statuses.Undelivered or Statuses.Failed => ReceiptStatus.Failed,
            _ => ReceiptStatus.Other   // queued, sent, sending: informational
        };
        request.Form.TryGetValue(Fields.ErrorCode, out var errorCode);
        return new[] { new ProviderReceipt(string.Format(EventIdFormat, sid, status), sid, mapped, errorCode is null ? null : string.Format(ReasonFormat, errorCode), null) };
    }
}
