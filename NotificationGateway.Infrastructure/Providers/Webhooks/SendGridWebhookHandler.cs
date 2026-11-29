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
    public string ProviderName => SendGridProvider.Key;

    public bool Verify(WebhookRequest request, string signingSecret)
    {
        var signature = request.Header("X-Twilio-Email-Event-Webhook-Signature");
        var timestamp = request.Header("X-Twilio-Email-Event-Webhook-Timestamp");
        if (string.IsNullOrWhiteSpace(signature) || string.IsNullOrWhiteSpace(timestamp)) return false;

        // Reject stale callbacks (replay window) in addition to event-id de-duplication.
        if (long.TryParse(timestamp, out var unix) && Math.Abs(DateTimeOffset.UtcNow.ToUnixTimeSeconds() - unix) > 600) return false;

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
            var messageId = e.TryGetProperty("sg_message_id", out var m) ? m.GetString() : null;
            var eventId = e.TryGetProperty("sg_event_id", out var id) ? id.GetString() : null;
            if (messageId is null || eventId is null) continue;

            var status = (e.TryGetProperty("event", out var ev) ? ev.GetString() : null) switch
            {
                "delivered" => ReceiptStatus.Delivered,
                "bounce" or "dropped" => ReceiptStatus.Failed,
                _ => ReceiptStatus.Other
            };
            DateTimeOffset? at = e.TryGetProperty("timestamp", out var ts) && ts.TryGetInt64(out var unix) ? DateTimeOffset.FromUnixTimeSeconds(unix) : null;
            var reason = e.TryGetProperty("reason", out var r) ? r.GetString() : null;

            // sg_message_id = "<X-Message-Id>.filter...": the prefix is what the send API returned.
            list.Add(new ProviderReceipt(eventId, messageId.Split('.')[0], status, reason, at));
        }
        return list;
    }
}
