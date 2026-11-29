using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using NotificationGateway.Application.Webhooks;

namespace NotificationGateway.Infrastructure.Providers;

/// <summary>
/// SendGrid Event Webhook (signed). Signature = ECDSA P-256 over (timestamp + body), base64 DER, in
/// X-Twilio-Email-Event-Webhook-Signature; timestamp in X-Twilio-Email-Event-Webhook-Timestamp.
/// The webhook's signing secret is SendGrid's verification public key (base64 SubjectPublicKeyInfo).
/// </summary>
public sealed class SendGridWebhookHandler : IProviderWebhookHandler
{
    public const string SignatureHeader = "X-Twilio-Email-Event-Webhook-Signature";
    public const string TimestampHeader = "X-Twilio-Email-Event-Webhook-Timestamp";

    /// <summary>Callbacks older than this are rejected (replay window).</summary>
    public static readonly TimeSpan MaxClockSkew = TimeSpan.FromMinutes(10);

    /// <summary>The message id prefix before this separator is the X-Message-Id returned by the send API.</summary>
    private const char MessageIdSeparator = '.';

    /// <summary>JSON fields of a SendGrid event.</summary>
    private static class Json
    {
        public const string MessageId = "sg_message_id";
        public const string EventId = "sg_event_id";
        public const string Event = "event";
        public const string Timestamp = "timestamp";
        public const string Reason = "reason";
    }

    /// <summary>Values of "event".</summary>
    private static class Events
    {
        public const string Delivered = "delivered";
        public const string Bounce = "bounce";
        public const string Dropped = "dropped";
    }

    public string ProviderName => SendGridProvider.Key;

    public bool Verify(WebhookRequest request, string signingSecret)
    {
        var signature = request.Header(SignatureHeader);
        var timestamp = request.Header(TimestampHeader);
        if (string.IsNullOrWhiteSpace(signature) || string.IsNullOrWhiteSpace(timestamp)) return false;

        // Reject stale callbacks (replay window) in addition to event-id de-duplication.
        if (long.TryParse(timestamp, out var unix) && Math.Abs(DateTimeOffset.UtcNow.ToUnixTimeSeconds() - unix) > MaxClockSkew.TotalSeconds) return false;

        try
        {
            using var ecdsa = ECDsa.Create();
            ecdsa.ImportSubjectPublicKeyInfo(Convert.FromBase64String(signingSecret), out _);
            return ecdsa.VerifyData(Encoding.UTF8.GetBytes(timestamp + request.Body), Convert.FromBase64String(signature),
                HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence);
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException)
        {
            return false;
        }
    }

    public IReadOnlyList<ProviderReceipt> Parse(WebhookRequest request)
    {
        using var doc = JsonDocument.Parse(request.Body);
        if (doc.RootElement.ValueKind != JsonValueKind.Array) return Array.Empty<ProviderReceipt>();

        var list = new List<ProviderReceipt>();
        foreach (var e in doc.RootElement.EnumerateArray())
        {
            var messageId = e.TryGetProperty(Json.MessageId, out var m) ? m.GetString() : null;
            var eventId = e.TryGetProperty(Json.EventId, out var id) ? id.GetString() : null;
            if (messageId is null || eventId is null) continue;

            var status = (e.TryGetProperty(Json.Event, out var ev) ? ev.GetString() : null) switch
            {
                Events.Delivered => ReceiptStatus.Delivered,
                Events.Bounce or Events.Dropped => ReceiptStatus.Failed,
                _ => ReceiptStatus.Other
            };
            DateTimeOffset? at = e.TryGetProperty(Json.Timestamp, out var ts) && ts.TryGetInt64(out var unix) ? DateTimeOffset.FromUnixTimeSeconds(unix) : null;
            var reason = e.TryGetProperty(Json.Reason, out var r) ? r.GetString() : null;

            // sg_message_id = "<X-Message-Id>.filter...": the prefix is what the send API returned.
            list.Add(new ProviderReceipt(eventId, messageId.Split(MessageIdSeparator)[0], status, reason, at));
        }
        return list;
    }
}
