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
/// Twilio WhatsApp. Settings: from (whatsapp sender number, or SenderIdentity), optional contentSid (approved template:
/// each body line becomes ContentVariables {"1":...,"2":...}), statusCallbackUrl, baseUrl. Secrets: accountSid, authToken.
/// </summary>
public sealed class TwilioWhatsAppProvider(IHttpClientFactory httpFactory) : ProviderBase
{
    public const string Key = "twilio-whatsapp";
    public override string ProviderName => Key;
    public override NotificationChannel Channel => NotificationChannel.WhatsApp;
    public override ProviderDescriptor Descriptor { get; } = new("Twilio WhatsApp",
        ProviderCapabilities.DeliveryReceipts | ProviderCapabilities.StatusQuery | ProviderCapabilities.SenderIdentity,
        Array.Empty<string>(), new[] { "accountSid", "authToken" });

    protected override IEnumerable<string> ValidateMore(JsonElement settings, IReadOnlyDictionary<string, string> secrets)
    {
        if (ProviderHttp.StringSetting(settings, "from") is null) yield return "Setting 'from' (WhatsApp sender number) is required.";
    }

    public override Task<NotificationResult> SendAsync(NotificationMessage message, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(message.Address))
            return Task.FromResult(NotificationResult.RecipientRejected("no_phone", "Recipient has no phone number."));

        var cfg = message.Configuration;
        static string Wa(string n) => n.StartsWith("whatsapp:") ? n : $"whatsapp:{n}";
        var form = new Dictionary<string, string>
        {
            ["To"] = Wa(message.Address),
            ["From"] = Wa(cfg.SenderIdentity ?? cfg.Setting("from") ?? string.Empty)
        };

        if (cfg.Setting("contentSid") is { } contentSid)
        {
            var lines = ProviderHttp.Lines(message.Body);
            form["ContentSid"] = contentSid;
            form["ContentVariables"] = JsonSerializer.Serialize(lines.Select((v, i) => (Key: (i + 1).ToString(), v)).ToDictionary(x => x.Key, x => x.v));
        }
        else
        {
            form["Body"] = message.Body;
        }
        return TwilioMessaging.SendAsync(httpFactory, cfg, form, ct);
    }
}
