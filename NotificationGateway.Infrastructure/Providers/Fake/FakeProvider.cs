using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using NotificationGateway.Application.Providers;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Infrastructure.Providers;

/// <summary>
/// Deterministic fake provider for demos and tests (one instance per channel: fake-email, fake-sms, ...).
/// Settings:
///   mode: success | transient | provider-failure | reject | uncertain | hang   (default success)
///   failFirst: N  → the first N calls for a delivery fail transiently, then succeed (retry tests)
///   latencyMs: N  → artificial latency
/// Every accepted message is recorded in <see cref="Sent"/> so tests can assert exactly what was sent (and how often).
/// </summary>
public sealed class FakeProvider(NotificationChannel channel) : ProviderBase
{
    public static readonly ConcurrentQueue<NotificationMessage> Sent = new();
    private static readonly ConcurrentDictionary<Guid, int> CallsPerDelivery = new();

    public override string ProviderName => KeyFor(channel);
    public override NotificationChannel Channel => channel;
    public override ProviderDescriptor Descriptor { get; } = new($"Fake {channel}",
        ProviderCapabilities.DeliveryReceipts | ProviderCapabilities.SenderIdentity, Array.Empty<string>(), Array.Empty<string>());

    public static string KeyFor(NotificationChannel channel) => $"fake-{channel.ToString().ToLowerInvariant()}";

    protected override IEnumerable<string> ValidateMore(JsonElement settings, IReadOnlyDictionary<string, string> secrets)
    {
        if (settings.TryGetProperty("mode", out var m) && m.GetString() is { } mode &&
            mode is not ("success" or "transient" or "provider-failure" or "reject" or "uncertain" or "hang"))
            yield return "Setting 'mode' must be success, transient, provider-failure, reject, uncertain or hang.";
    }

    public override async Task<NotificationResult> SendAsync(NotificationMessage message, CancellationToken ct)
    {
        var cfg = message.Configuration;
        if (int.TryParse(cfg.Setting("latencyMs"), out var latency) && latency > 0) await Task.Delay(latency, ct);

        var call = CallsPerDelivery.AddOrUpdate(message.DeliveryId, 1, (_, n) => n + 1);
        if (int.TryParse(cfg.Setting("failFirst"), out var failFirst) && call <= failFirst)
            return NotificationResult.Transient("fake_transient", $"Fake transient failure {call}/{failFirst}.", 503);

        switch (cfg.Setting("mode") ?? "success")
        {
            case "transient": return NotificationResult.Transient("fake_transient", "Fake provider unavailable.", 503);
            case "provider-failure": return NotificationResult.ProviderFailure("fake_auth", "Fake provider rejected credentials.", 401);
            case "reject": return NotificationResult.RecipientRejected("fake_invalid_recipient", "Fake provider rejected the recipient.", 400);
            case "uncertain": return NotificationResult.Uncertain("fake_timeout", "Fake provider timed out after the request was sent.");
            case "hang":
                await Task.Delay(Timeout.Infinite, ct);   // the dispatcher's timeout cancels this
                break;
        }

        Sent.Enqueue(message);
        return NotificationResult.Accepted($"fake-{Guid.NewGuid():N}", 202);
    }

    public static void Reset()
    {
        Sent.Clear();
        CallsPerDelivery.Clear();
    }
}
