using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using NotificationGateway.Application.Webhooks;

namespace NotificationGateway.Infrastructure.Providers;

/// <summary>
/// WhatsApp Business Cloud API (Meta) status webhooks.
/// X-Hub-Signature-256 = "sha256=" + hex(HMAC-SHA256(appSecret, rawBody)); the webhook's signing secret is the Meta
/// app secret. Meta sends no signed timestamp, so replay protection relies on (message id + status) event de-duplication.
/// Subscription verification (GET hub.challenge) is handled by WebhookService using the webhook's public token.
/// </summary>
public sealed class MetaWhatsAppWebhookHandler : IProviderWebhookHandler
{
    public string ProviderName => MetaWhatsAppProvider.Key;

    public bool Verify(WebhookRequest request, string signingSecret)
    {
        var header = request.Header("X-Hub-Signature-256");
        if (string.IsNullOrWhiteSpace(header) || !header.StartsWith("sha256=", StringComparison.OrdinalIgnoreCase)) return false;
        var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(signingSecret), Encoding.UTF8.GetBytes(request.Body));
        try { return CryptographicOperations.FixedTimeEquals(expected, Convert.FromHexString(header[7..])); }
        catch (FormatException) { return false; }
    }

    public IReadOnlyList<ProviderReceipt> Parse(WebhookRequest request)
    {
        var list = new List<ProviderReceipt>();
        using var doc = JsonDocument.Parse(request.Body);
        if (!doc.RootElement.TryGetProperty("entry", out var entries)) return list;

        foreach (var entry in entries.EnumerateArray())
        {
            if (!entry.TryGetProperty("changes", out var changes)) continue;
            foreach (var change in changes.EnumerateArray())
            {
                if (!change.TryGetProperty("value", out var value) || !value.TryGetProperty("statuses", out var statuses)) continue;
                foreach (var st in statuses.EnumerateArray())
                {
                    var id = st.TryGetProperty("id", out var i) ? i.GetString() : null;
                    var status = st.TryGetProperty("status", out var s) ? s.GetString() : null;
                    if (id is null || status is null) continue;

                    DateTimeOffset? at = st.TryGetProperty("timestamp", out var ts) && long.TryParse(ts.GetString(), out var unix)
                        ? DateTimeOffset.FromUnixTimeSeconds(unix) : null;
                    string? reason = null;
                    if (st.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Array && errors.GetArrayLength() > 0)
                        reason = errors[0].TryGetProperty("title", out var t) ? t.GetString() : errors[0].GetRawText();

                    var mapped = status switch
                    {
                        "delivered" or "read" => ReceiptStatus.Delivered,
                        "failed" => ReceiptStatus.Failed,
                        _ => ReceiptStatus.Other
                    };
                    list.Add(new ProviderReceipt($"{id}:{status}", id, mapped, reason, at));
                }
            }
        }
        return list;
    }
}
