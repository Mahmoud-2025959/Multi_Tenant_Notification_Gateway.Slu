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
/// Voice call that reads the rendered body (text-to-speech). Settings: from (or SenderIdentity), voiceLanguage (optional:
/// default ar-EG for Arabic text, en-US otherwise), statusCallbackUrl, baseUrl. Secrets: accountSid, authToken.
/// </summary>
public sealed partial class TwilioVoiceProvider(IHttpClientFactory httpFactory) : ProviderBase
{
    public const string Key = "twilio-voice";
    public override string ProviderName => Key;
    public override NotificationChannel Channel => NotificationChannel.Voice;
    public override ProviderDescriptor Descriptor { get; } = new("Twilio Voice (text-to-speech)",
        ProviderCapabilities.SenderIdentity | ProviderCapabilities.StatusQuery, Array.Empty<string>(), new[] { "accountSid", "authToken" });

    protected override IEnumerable<string> ValidateMore(JsonElement settings, IReadOnlyDictionary<string, string> secrets)
    {
        if (ProviderHttp.StringSetting(settings, "from") is null) yield return "Setting 'from' (caller number) is required.";
    }

    public override async Task<NotificationResult> SendAsync(NotificationMessage message, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(message.Address) || !E164().IsMatch(message.Address))
            return NotificationResult.RecipientRejected("invalid_phone", "Phone number must be in E.164 format.");

        var cfg = message.Configuration;
        var language = cfg.Setting("voiceLanguage") ?? (ProviderHttp.LooksArabic(message.Body) ? "ar-EG" : "en-US");
        var twiml = $"<Response><Say language=\"{SecurityElement.Escape(language)}\">{SecurityElement.Escape(message.Body)}</Say></Response>";

        var sid = cfg.Secret("accountSid");
        var form = new Dictionary<string, string>
        {
            ["To"] = message.Address,
            ["From"] = cfg.SenderIdentity ?? cfg.Setting("from") ?? string.Empty,
            ["Twiml"] = twiml
        };
        if (cfg.Setting("statusCallbackUrl") is { } callback) form["StatusCallback"] = callback;

        var baseUrl = cfg.Setting("baseUrl") ?? "https://api.twilio.com";
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl.TrimEnd('/')}/2010-04-01/Accounts/{sid}/Calls.json")
        {
            Content = new FormUrlEncodedContent(form)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic",
            Convert.ToBase64String(Encoding.ASCII.GetBytes($"{sid}:{cfg.Secret("authToken")}")));

        var (response, body, failure) = await ProviderHttp.SendAsync(httpFactory, TwilioMessaging.HttpClientName, request, ct);
        if (failure is not null) return failure;
        return response!.IsSuccessStatusCode
            ? NotificationResult.Accepted(ProviderHttp.JsonString(body, "sid"), (int)response.StatusCode)
            : ClassifyHttpFailure(response.StatusCode, body, badRequestMeansRecipient: false);
    }

    [GeneratedRegex(@"^\+[1-9]\d{6,14}$")]
    private static partial Regex E164();
}
