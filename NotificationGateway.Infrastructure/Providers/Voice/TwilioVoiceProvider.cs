using System.Security;
using System.Text.Json;
using NotificationGateway.Application.Common;
using NotificationGateway.Application.Providers;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Infrastructure.Providers;

/// <summary>
/// Voice call that reads the rendered body (text-to-speech). Settings: from (or SenderIdentity), voiceLanguage (optional:
/// default ar-EG for Arabic text, en-US otherwise), statusCallbackUrl, baseUrl. Secrets: accountSid, authToken.
/// </summary>
public sealed class TwilioVoiceProvider(IHttpClientFactory httpFactory) : ProviderBase
{
    public const string Key = "twilio-voice";
    public const string DisplayName = "Twilio Voice (text-to-speech)";
    public const string ArabicVoice = "ar-EG";
    public const string EnglishVoice = "en-US";
    private const string TwimlFormat = "<Response><Say language=\"{0}\">{1}</Say></Response>";

    public override string ProviderName => Key;
    public override NotificationChannel Channel => NotificationChannel.Voice;
    public override ProviderDescriptor Descriptor { get; } = new(DisplayName,
        ProviderCapabilities.SenderIdentity | ProviderCapabilities.StatusQuery, Array.Empty<string>(),
        new[] { ProviderSecretNames.AccountSid, ProviderSecretNames.AuthToken });

    protected override IEnumerable<ValidationError> ValidateMore(JsonElement settings, IReadOnlyDictionary<string, string> secrets)
    {
        if (ProviderHttp.StringSetting(settings, ProviderSettingNames.From) is null)
            yield return Invalid(AppMessages.Providers.SettingRequired, ProviderSettingNames.From);
    }

    public override async Task<NotificationResult> SendAsync(NotificationMessage message, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(message.Address) || !TwilioMessaging.E164().IsMatch(message.Address))
            return NotificationResult.RecipientRejected(ProviderMessages.InvalidPhone);

        var cfg = message.Configuration;
        var language = cfg.Setting(TwilioMessaging.Settings.VoiceLanguage) ?? (ProviderHttp.LooksArabic(message.Body) ? ArabicVoice : EnglishVoice);
        var twiml = string.Format(TwimlFormat, SecurityElement.Escape(language), SecurityElement.Escape(message.Body));

        var form = new Dictionary<string, string>
        {
            [TwilioMessaging.Fields.To] = message.Address,
            [TwilioMessaging.Fields.From] = cfg.SenderIdentity ?? cfg.Setting(ProviderSettingNames.From) ?? string.Empty,
            [TwilioMessaging.Fields.Twiml] = twiml
        };

        using var request = TwilioMessaging.CreateRequest(cfg, TwilioMessaging.CallsResource, form);
        var (response, body, failure) = await ProviderHttp.SendAsync(httpFactory, TwilioMessaging.HttpClientName, request, ct);
        if (failure is not null) return failure;
        return response!.IsSuccessStatusCode
            ? NotificationResult.Accepted(ProviderHttp.JsonString(body, TwilioMessaging.Json.Sid), (int)response.StatusCode)
            : ClassifyHttpFailure(response.StatusCode, body, badRequestMeansRecipient: false);
    }
}
