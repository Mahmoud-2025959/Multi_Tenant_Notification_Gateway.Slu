using System.Text.Json;
using NotificationGateway.Application.Common;
using NotificationGateway.Application.Providers;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Infrastructure.Providers;

/// <summary>
/// Twilio Programmable Messaging (SMS) over HTTPS.
/// Settings: from (or SenderIdentity) OR messagingServiceSid, optional statusCallbackUrl, optional baseUrl (https).
/// Secrets: accountSid, authToken.
/// </summary>
public sealed class TwilioSmsProvider(IHttpClientFactory httpFactory) : ProviderBase
{
    public const string Key = "twilio-sms";
    public const string DisplayName = "Twilio SMS";
    public const string HttpClientName = TwilioMessaging.HttpClientName;
    public override string ProviderName => Key;
    public override NotificationChannel Channel => NotificationChannel.Sms;
    public override ProviderDescriptor Descriptor { get; } = new(DisplayName,
        ProviderCapabilities.DeliveryReceipts | ProviderCapabilities.StatusQuery | ProviderCapabilities.SenderIdentity,
        Array.Empty<string>(), new[] { ProviderSecretNames.AccountSid, ProviderSecretNames.AuthToken });

    protected override IEnumerable<ValidationError> ValidateMore(JsonElement settings, IReadOnlyDictionary<string, string> secrets)
    {
        string? Get(string name) => ProviderHttp.StringSetting(settings, name);
        if (Get(ProviderSettingNames.From) is null && Get(ProviderSettingNames.MessagingServiceSid) is null)
            yield return Invalid(AppMessages.Providers.EitherSettingRequired, ProviderSettingNames.From, ProviderSettingNames.MessagingServiceSid);
        if (Get(ProviderSettingNames.StatusCallbackUrl) is { } callback && !IsHttpsUrl(callback))
            yield return Invalid(AppMessages.Providers.SettingMustBeHttpsUrl, ProviderSettingNames.StatusCallbackUrl);
        if (Get(ProviderSettingNames.BaseUrl) is { } baseUrl && !IsHttpsUrl(baseUrl))
            yield return Invalid(AppMessages.Providers.SettingMustBeHttpsUrl, ProviderSettingNames.BaseUrl);
    }

    public override Task<NotificationResult> SendAsync(NotificationMessage message, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(message.Address) || !TwilioMessaging.E164().IsMatch(message.Address))
            return Task.FromResult(NotificationResult.RecipientRejected(ProviderMessages.InvalidPhone));

        var cfg = message.Configuration;
        var form = new Dictionary<string, string> { [TwilioMessaging.Fields.To] = message.Address, [TwilioMessaging.Fields.Body] = message.Body };
        if (cfg.Setting(ProviderSettingNames.MessagingServiceSid) is { } serviceSid) form[TwilioMessaging.Fields.MessagingServiceSid] = serviceSid;
        else form[TwilioMessaging.Fields.From] = cfg.SenderIdentity ?? cfg.Setting(ProviderSettingNames.From) ?? string.Empty;

        return TwilioMessaging.SendAsync(httpFactory, cfg, form, ct);
    }
}
