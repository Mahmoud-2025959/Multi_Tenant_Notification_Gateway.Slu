using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using NotificationGateway.Application.Webhooks;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Infrastructure.Providers;

/// <summary>
/// Fake provider receipts (the reference implementation of a signed, timestamped callback).
/// Headers: X-Fake-Timestamp = unix seconds; X-Fake-Signature = hex(HMAC-SHA256(secret, "{timestamp}.{body}")).
/// Signing the timestamp together with the body means an attacker cannot replay an old body with a fresh timestamp;
/// callbacks older than 5 minutes are rejected, and event ids are de-duplicated on top of that.
/// Body: { "events": [ { "eventId": "...", "providerMessageId": "...", "status": "delivered|failed", "reason": "..." } ] }
/// </summary>
public sealed class FakeWebhookHandler(NotificationChannel channel) : IProviderWebhookHandler
{
    public string ProviderName => FakeProvider.KeyFor(channel);

    public static readonly TimeSpan MaxClockSkew = TimeSpan.FromMinutes(5);

    public const string SignatureHeader = "X-Fake-Signature";
    public const string TimestampHeader = "X-Fake-Timestamp";
    private const string SignedPayloadFormat = "{0}.{1}";

    /// <summary>JSON fields of the fake receipt body.</summary>
    public static class Json
    {
        public const string Events = "events";
        public const string EventId = "eventId";
        public const string ProviderMessageId = "providerMessageId";
        public const string Status = "status";
        public const string Reason = "reason";
    }

    /// <summary>Values of "status".</summary>
    public static class Statuses
    {
        public const string Delivered = "delivered";
        public const string Failed = "failed";
        public const string Undelivered = "undelivered";
        public const string Bounced = "bounced";
    }

    public bool Verify(WebhookRequest request, string signingSecret)
    {
        var header = request.Header(SignatureHeader);
        var timestamp = request.Header(TimestampHeader);
        if (string.IsNullOrWhiteSpace(header) || !long.TryParse(timestamp, out var unix)) return false;
        if (Math.Abs(DateTimeOffset.UtcNow.ToUnixTimeSeconds() - unix) > MaxClockSkew.TotalSeconds) return false;

        var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(signingSecret), Encoding.UTF8.GetBytes(string.Format(SignedPayloadFormat, timestamp, request.Body)));
        try { return CryptographicOperations.FixedTimeEquals(expected, Convert.FromHexString(header)); }
        catch (FormatException) { return false; }
    }

    public IReadOnlyList<ProviderReceipt> Parse(WebhookRequest request)
    {
        using var doc = JsonDocument.Parse(request.Body);
        if (!doc.RootElement.TryGetProperty(Json.Events, out var events)) return Array.Empty<ProviderReceipt>();
        return events.EnumerateArray().Select(e => new ProviderReceipt(
            e.GetProperty(Json.EventId).GetString()!,
            e.GetProperty(Json.ProviderMessageId).GetString()!,
            (e.GetProperty(Json.Status).GetString() ?? string.Empty).ToLowerInvariant() switch
            {
                Statuses.Delivered => ReceiptStatus.Delivered,
                Statuses.Failed or Statuses.Undelivered or Statuses.Bounced => ReceiptStatus.Failed,
                _ => ReceiptStatus.Other
            },
            e.TryGetProperty(Json.Reason, out var r) ? r.GetString() : null,
            null)).ToList();
    }

    public static string Sign(string secret, string body, long unixTimestamp) =>
        Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(string.Format(SignedPayloadFormat, unixTimestamp, body))));
}
