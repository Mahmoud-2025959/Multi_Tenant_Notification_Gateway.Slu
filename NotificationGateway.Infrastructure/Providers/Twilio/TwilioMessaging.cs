using System.Net.Http.Headers;
using System.Text;
using System.Text.RegularExpressions;
using NotificationGateway.Application.Providers;

namespace NotificationGateway.Infrastructure.Providers;

/// <summary>
/// Twilio REST API shared by Twilio SMS, WhatsApp and Voice: same base URL, Basic auth, form fields, errors and receipts.
/// </summary>
internal static partial class TwilioMessaging
{
    public const string HttpClientName = "twilio";
    public const string DefaultBaseUrl = "https://api.twilio.com";

    /// <summary>Resources under <c>/2010-04-01/Accounts/{sid}/</c>.</summary>
    public const string MessagesResource = "Messages.json";
    public const string CallsResource = "Calls.json";

    /// <summary>Form fields of the Messages and Calls APIs.</summary>
    public static class Fields
    {
        public const string To = "To";
        public const string From = "From";
        public const string Body = "Body";
        public const string MessagingServiceSid = "MessagingServiceSid";
        public const string StatusCallback = "StatusCallback";
        public const string ContentSid = "ContentSid";
        public const string ContentVariables = "ContentVariables";
        public const string Twiml = "Twiml";
    }

    /// <summary>JSON fields of Twilio responses.</summary>
    public static class Json
    {
        public const string Sid = "sid";
        public const string Code = "code";
        public const string Message = "message";
    }

    /// <summary>Settings specific to Twilio adapters.</summary>
    public static class Settings
    {
        public const string ContentSid = "contentSid";
        public const string VoiceLanguage = "voiceLanguage";
    }

    /// <summary>Address prefix of WhatsApp numbers ("whatsapp:+2010...").</summary>
    public const string WhatsAppAddressPrefix = "whatsapp:";

    private const string AccountPathFormat = "{0}/2010-04-01/Accounts/{1}/{2}";

    // 21211 invalid number, 21614 not mobile, 21610 unsubscribed, 21408 region not enabled, 63003/63024 WhatsApp recipient errors.
    private static readonly HashSet<string> RecipientErrors = new() { "21211", "21614", "21610", "21408", "63003", "63024" };

    [GeneratedRegex(@"^\+[1-9]\d{6,14}$")]
    public static partial Regex E164();

    public static HttpRequestMessage CreateRequest(ProviderConfigurationContext cfg, string resource, Dictionary<string, string> form)
    {
        var sid = cfg.Secret(ProviderSecretNames.AccountSid);
        if (cfg.Setting(ProviderSettingNames.StatusCallbackUrl) is { } callback) form[Fields.StatusCallback] = callback;

        var baseUrl = (cfg.Setting(ProviderSettingNames.BaseUrl) ?? DefaultBaseUrl).TrimEnd('/');
        var request = new HttpRequestMessage(HttpMethod.Post, string.Format(AccountPathFormat, baseUrl, sid, resource))
        {
            Content = new FormUrlEncodedContent(form)
        };
        var credentials = string.Format(ProviderHttpValues.BasicCredentialsFormat, sid, cfg.Secret(ProviderSecretNames.AuthToken));
        request.Headers.Authorization = new AuthenticationHeaderValue(ProviderHttpValues.BasicScheme,
            Convert.ToBase64String(Encoding.ASCII.GetBytes(credentials)));
        return request;
    }

    /// <summary>Sends through the Messages API and classifies the answer.</summary>
    public static async Task<NotificationResult> SendAsync(IHttpClientFactory factory, ProviderConfigurationContext cfg,
        Dictionary<string, string> form, CancellationToken ct)
    {
        using var request = CreateRequest(cfg, MessagesResource, form);
        var (response, body, failure) = await ProviderHttp.SendAsync(factory, HttpClientName, request, ct);
        if (failure is not null) return failure;

        if (response!.IsSuccessStatusCode)
            return NotificationResult.Accepted(ProviderHttp.JsonString(body, Json.Sid), (int)response.StatusCode);

        var code = ProviderHttp.JsonString(body, Json.Code);
        if ((int)response.StatusCode == 400 && code is not null && RecipientErrors.Contains(code))
            return NotificationResult.RecipientRejected(ProviderErrorCodes.TwilioPrefix + code, ProviderHttp.JsonString(body, Json.Message) ?? body, 400);
        return ProviderBase.Classify(response.StatusCode, body, badRequestMeansRecipient: false);
    }
}
