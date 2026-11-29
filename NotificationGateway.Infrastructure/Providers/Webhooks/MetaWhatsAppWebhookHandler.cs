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
    public const string SignatureHeader = "X-Hub-Signature-256";
    public const string SignaturePrefix = "sha256=";
    private const string EventIdFormat = "{0}:{1}";

    /// <summary>JSON fields of a Meta status webhook.</summary>
    private static class Json
    {
        public const string Entry = "entry";
        public const string Changes = "changes";
        public const string Value = "value";
        public const string Statuses = "statuses";
        public const string Id = "id";
        public const string Status = "status";
        public const string Timestamp = "timestamp";
        public const string Errors = "errors";
        public const string Title = "title";
    }

    /// <summary>Values of "status".</summary>
    private static class Statuses
    {
        public const string Delivered = "delivered";
        public const string Read = "read";
        public const string Failed = "failed";
    }

    public string ProviderName => MetaWhatsAppProvider.Key;

    public bool Verify(WebhookRequest request, string signingSecret)
    {
        var header = request.Header(SignatureHeader);
        if (string.IsNullOrWhiteSpace(header) || !header.StartsWith(SignaturePrefix, StringComparison.OrdinalIgnoreCase)) return false;
        var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(signingSecret), Encoding.UTF8.GetBytes(request.Body));
        try { return CryptographicOperations.FixedTimeEquals(expected, Convert.FromHexString(header[SignaturePrefix.Length..])); }
        catch (FormatException) { return false; }
    }

    public IReadOnlyList<ProviderReceipt> Parse(WebhookRequest request)
    {
        var list = new List<ProviderReceipt>();
        using var doc = JsonDocument.Parse(request.Body);
        if (!doc.RootElement.TryGetProperty(Json.Entry, out var entries)) return list;

        foreach (var entry in entries.EnumerateArray())
        {
            if (!entry.TryGetProperty(Json.Changes, out var changes)) continue;
            foreach (var change in changes.EnumerateArray())
            {
                if (!change.TryGetProperty(Json.Value, out var value) || !value.TryGetProperty(Json.Statuses, out var statuses)) continue;
                foreach (var st in statuses.EnumerateArray())
                {
                    var id = st.TryGetProperty(Json.Id, out var i) ? i.GetString() : null;
                    var status = st.TryGetProperty(Json.Status, out var s) ? s.GetString() : null;
                    if (id is null || status is null) continue;

                    DateTimeOffset? at = st.TryGetProperty(Json.Timestamp, out var ts) && long.TryParse(ts.GetString(), out var unix)
                        ? DateTimeOffset.FromUnixTimeSeconds(unix) : null;
                    string? reason = null;
                    if (st.TryGetProperty(Json.Errors, out var errors) && errors.ValueKind == JsonValueKind.Array && errors.GetArrayLength() > 0)
                        reason = errors[0].TryGetProperty(Json.Title, out var t) ? t.GetString() : errors[0].GetRawText();

                    var mapped = status switch
                    {
                        Statuses.Delivered or Statuses.Read => ReceiptStatus.Delivered,
                        Statuses.Failed => ReceiptStatus.Failed,
                        _ => ReceiptStatus.Other
                    };
                    list.Add(new ProviderReceipt(string.Format(EventIdFormat, id, status), id, mapped, reason, at));
                }
            }
        }
        return list;
    }
}
