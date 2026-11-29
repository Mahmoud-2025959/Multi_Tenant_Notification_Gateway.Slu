using System.Collections.Concurrent;
using System.Text.Json;
using NotificationGateway.Application.Common;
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
    public const string KeyPrefix = "fake-";
    private const int UnavailableStatus = 503;
    private const int UnauthorizedStatus = 401;
    private const int BadRequestStatus = 400;
    private const int AcceptedStatus = 202;

    /// <summary>Values of the "mode" setting.</summary>
    public static class Modes
    {
        public const string Success = "success";
        public const string Transient = "transient";
        public const string ProviderFailure = "provider-failure";
        public const string Reject = "reject";
        public const string Uncertain = "uncertain";
        public const string Hang = "hang";
        public static readonly string[] All = { Success, Transient, ProviderFailure, Reject, Uncertain, Hang };
    }

    public static readonly ConcurrentQueue<NotificationMessage> Sent = new();
    private static readonly ConcurrentDictionary<Guid, int> CallsPerDelivery = new();

    public override string ProviderName => KeyFor(channel);
    public override NotificationChannel Channel => channel;
    public override ProviderDescriptor Descriptor { get; } = new($"Fake {channel}",
        ProviderCapabilities.DeliveryReceipts | ProviderCapabilities.SenderIdentity, Array.Empty<string>(), Array.Empty<string>());

    public static string KeyFor(NotificationChannel channel) => KeyPrefix + channel.ToString().ToLowerInvariant();

    protected override IEnumerable<ValidationError> ValidateMore(JsonElement settings, IReadOnlyDictionary<string, string> secrets)
    {
        if (settings.TryGetProperty(ProviderSettingNames.Mode, out var m) && m.GetString() is { } mode && !Modes.All.Contains(mode))
            yield return Invalid(AppMessages.Providers.SettingAllowedValues, ProviderSettingNames.Mode, string.Join(MessageFormatting.ListSeparator, Modes.All));
    }

    public override async Task<NotificationResult> SendAsync(NotificationMessage message, CancellationToken ct)
    {
        var cfg = message.Configuration;
        if (int.TryParse(cfg.Setting(ProviderSettingNames.LatencyMs), out var latency) && latency > 0) await Task.Delay(latency, ct);

        var call = CallsPerDelivery.AddOrUpdate(message.DeliveryId, 1, (_, n) => n + 1);
        if (int.TryParse(cfg.Setting(ProviderSettingNames.FailFirst), out var failFirst) && call <= failFirst)
            return NotificationResult.Transient(ProviderMessages.FakeTransientCall, UnavailableStatus, call, failFirst);

        switch (cfg.Setting(ProviderSettingNames.Mode) ?? Modes.Success)
        {
            case Modes.Transient: return NotificationResult.Transient(ProviderMessages.FakeUnavailable, UnavailableStatus);
            case Modes.ProviderFailure: return NotificationResult.ProviderFailure(ProviderMessages.FakeAuth, UnauthorizedStatus);
            case Modes.Reject: return NotificationResult.RecipientRejected(ProviderMessages.FakeRejected, BadRequestStatus);
            case Modes.Uncertain: return NotificationResult.Uncertain(ProviderMessages.FakeTimeout);
            case Modes.Hang:
                await Task.Delay(Timeout.Infinite, ct);   // the dispatcher's timeout cancels this
                break;
        }

        Sent.Enqueue(message);
        return NotificationResult.Accepted(KeyPrefix + Guid.NewGuid().ToString("N"), AcceptedStatus);
    }

    public static void Reset()
    {
        Sent.Clear();
        CallsPerDelivery.Clear();
    }
}
