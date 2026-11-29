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

    public bool Verify(WebhookRequest request, string signingSecret)
    {
        var header = request.Header("X-Fake-Signature");
        var timestamp = request.Header("X-Fake-Timestamp");
        if (string.IsNullOrWhiteSpace(header) || !long.TryParse(timestamp, out var unix)) return false;
        if (Math.Abs(DateTimeOffset.UtcNow.ToUnixTimeSeconds() - unix) > MaxClockSkew.TotalSeconds) return false;

        var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(signingSecret), Encoding.UTF8.GetBytes($"{timestamp}.{request.Body}"));
        try { return CryptographicOperations.FixedTimeEquals(expected, Convert.FromHexString(header)); }
        catch (FormatException) { return false; }
    }

    public IReadOnlyList<ProviderReceipt> Parse(WebhookRequest request)
    {
        using var doc = JsonDocument.Parse(request.Body);
        if (!doc.RootElement.TryGetProperty("events", out var events)) return Array.Empty<ProviderReceipt>();
        return events.EnumerateArray().Select(e => new ProviderReceipt(
            e.GetProperty("eventId").GetString()!,
            e.GetProperty("providerMessageId").GetString()!,
            (e.GetProperty("status").GetString() ?? "").ToLowerInvariant() switch
            {
                "delivered" => ReceiptStatus.Delivered,
                "failed" or "undelivered" or "bounced" => ReceiptStatus.Failed,
                _ => ReceiptStatus.Other
            },
            e.TryGetProperty("reason", out var r) ? r.GetString() : null,
            null)).ToList();
    }

    public static string Sign(string secret, string body, long unixTimestamp) =>
        Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes($"{unixTimestamp}.{body}")));
}
