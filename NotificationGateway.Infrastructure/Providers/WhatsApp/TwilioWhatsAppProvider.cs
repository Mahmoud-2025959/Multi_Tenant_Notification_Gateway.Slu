using System.Globalization;
using System.Text.Json;
using NotificationGateway.Application.Common;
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
    public const string DisplayName = "Twilio WhatsApp";
    public override string ProviderName => Key;
    public override NotificationChannel Channel => NotificationChannel.WhatsApp;
    public override ProviderDescriptor Descriptor { get; } = new(DisplayName,
        ProviderCapabilities.DeliveryReceipts | ProviderCapabilities.StatusQuery | ProviderCapabilities.SenderIdentity,
        Array.Empty<string>(), new[] { ProviderSecretNames.AccountSid, ProviderSecretNames.AuthToken });

    protected override IEnumerable<ValidationError> ValidateMore(JsonElement settings, IReadOnlyDictionary<string, string> secrets)
    {
        if (ProviderHttp.StringSetting(settings, ProviderSettingNames.From) is null)
            yield return Invalid(AppMessages.Providers.SettingRequired, ProviderSettingNames.From);
    }

    public override Task<NotificationResult> SendAsync(NotificationMessage message, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(message.Address))
            return Task.FromResult(NotificationResult.RecipientRejected(ProviderMessages.NoPhone));

        var cfg = message.Configuration;
        static string WhatsApp(string number) =>
            number.StartsWith(TwilioMessaging.WhatsAppAddressPrefix, StringComparison.Ordinal) ? number : TwilioMessaging.WhatsAppAddressPrefix + number;

        var form = new Dictionary<string, string>
        {
            [TwilioMessaging.Fields.To] = WhatsApp(message.Address),
            [TwilioMessaging.Fields.From] = WhatsApp(cfg.SenderIdentity ?? cfg.Setting(ProviderSettingNames.From) ?? string.Empty)
        };

        if (cfg.Setting(TwilioMessaging.Settings.ContentSid) is { } contentSid)
        {
            var lines = ProviderHttp.Lines(message.Body);
            form[TwilioMessaging.Fields.ContentSid] = contentSid;
            form[TwilioMessaging.Fields.ContentVariables] = JsonSerializer.Serialize(
                lines.Select((value, index) => (Key: (index + 1).ToString(CultureInfo.InvariantCulture), value)).ToDictionary(x => x.Key, x => x.value));
        }
        else
        {
            form[TwilioMessaging.Fields.Body] = message.Body;
        }
        return TwilioMessaging.SendAsync(httpFactory, cfg, form, ct);
    }
}
