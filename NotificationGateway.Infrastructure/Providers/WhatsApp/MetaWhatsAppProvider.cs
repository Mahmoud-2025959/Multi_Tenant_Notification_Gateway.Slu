using System.Net.Http.Headers;
using System.Net.Mime;
using System.Text;
using System.Text.Json;
using NotificationGateway.Application.Common;
using NotificationGateway.Application.Providers;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Infrastructure.Providers;

/// <summary>
/// WhatsApp Business Cloud API (Meta Graph API).
/// Settings: phoneNumberId, apiVersion (default v20.0), messageType = "template" (default) | "text", languageCode (optional),
///           templateName (optional fallback), baseUrl (optional, https).
/// Secrets:  accessToken.
/// Template mode (business-initiated messages need a pre-approved template): the gateway template SUBJECT is the approved
/// Meta template name, and each line of the BODY is one positional parameter. Text mode sends the body as free text
/// (only allowed inside the 24-hour customer service window).
/// </summary>
public sealed class MetaWhatsAppProvider(IHttpClientFactory httpFactory) : ProviderBase
{
    public const string Key = "meta-whatsapp";
    public const string DisplayName = "WhatsApp Business Cloud API (Meta)";
    public const string HttpClientName = "meta";
    public const string DefaultBaseUrl = "https://graph.facebook.com";
    public const string DefaultApiVersion = "v20.0";
    public const string ApiVersionSetting = "apiVersion";
    private const string MessagesPathFormat = "{0}/{1}/{2}/messages";

    /// <summary>Values of the "messageType" setting.</summary>
    public static class MessageTypes
    {
        public const string Template = "template";
        public const string Text = "text";
        public static readonly string[] All = { Template, Text };
    }

    /// <summary>Fixed values of the Graph API payload.</summary>
    private static class Payload
    {
        public const string MessagingProduct = "whatsapp";
        public const string IndividualRecipient = "individual";
        public const string BodyComponent = "body";
        public const string TextParameter = "text";
    }

    /// <summary>JSON paths of Graph API responses.</summary>
    private static class Json
    {
        public const string Messages = "messages";
        public const string First = "0";
        public const string Id = "id";
        public const string Error = "error";
        public const string Code = "code";
        public const string Message = "message";
    }

    private const string ArabicLanguage = "ar";
    private const string EnglishLanguage = "en";
    private const string ErrorCodePrefix = "meta_";

    /// <summary>The Graph API expects the number without the leading "+".</summary>
    private const string InternationalPrefix = "+";

    /// <summary>Graph API error code for an expired or invalid access token.</summary>
    private const string InvalidTokenCode = "190";

    // Meta error codes that mean "this recipient cannot get this message" (another provider would fail the same way).
    private static readonly HashSet<string> RecipientErrors = new() { "131026", "131030", "131051", "131047", "100" };

    public override string ProviderName => Key;
    public override NotificationChannel Channel => NotificationChannel.WhatsApp;
    public override ProviderDescriptor Descriptor { get; } = new(DisplayName,
        ProviderCapabilities.DeliveryReceipts, new[] { ProviderSettingNames.PhoneNumberId }, new[] { ProviderSecretNames.AccessToken });

    protected override IEnumerable<ValidationError> ValidateMore(JsonElement settings, IReadOnlyDictionary<string, string> secrets)
    {
        if (ProviderHttp.StringSetting(settings, ProviderSettingNames.MessageType) is { } type && !MessageTypes.All.Contains(type))
            yield return Invalid(AppMessages.Providers.SettingAllowedValues, ProviderSettingNames.MessageType, string.Join(MessageFormatting.ListSeparator, MessageTypes.All));
        if (ProviderHttp.StringSetting(settings, ProviderSettingNames.BaseUrl) is { } url && !IsHttpsUrl(url))
            yield return Invalid(AppMessages.Providers.SettingMustBeHttpsUrl, ProviderSettingNames.BaseUrl);
    }

    public override async Task<NotificationResult> SendAsync(NotificationMessage message, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(message.Address))
            return NotificationResult.RecipientRejected(ProviderMessages.NoPhone);

        var cfg = message.Configuration;
        var to = message.Address.Replace(InternationalPrefix, string.Empty).Trim();
        var language = cfg.Setting(ProviderSettingNames.LanguageCode) ?? (ProviderHttp.LooksArabic(message.Body) ? ArabicLanguage : EnglishLanguage);

        object payload;
        if ((cfg.Setting(ProviderSettingNames.MessageType) ?? MessageTypes.Template) == MessageTypes.Text)
        {
            payload = new
            {
                messaging_product = Payload.MessagingProduct, recipient_type = Payload.IndividualRecipient, to,
                type = MessageTypes.Text, text = new { body = message.Body }
            };
        }
        else
        {
            var templateName = message.Subject ?? cfg.Setting(ProviderSettingNames.TemplateName);
            if (string.IsNullOrWhiteSpace(templateName))
                return NotificationResult.ProviderFailure(ProviderMessages.NoWhatsAppTemplate);

            payload = new
            {
                messaging_product = Payload.MessagingProduct,
                recipient_type = Payload.IndividualRecipient,
                to,
                type = MessageTypes.Template,
                template = new
                {
                    name = templateName,
                    language = new { code = language },
                    components = new[]
                    {
                        new
                        {
                            type = Payload.BodyComponent,
                            parameters = ProviderHttp.Lines(message.Body).Select(p => new { type = Payload.TextParameter, text = p }).ToArray()
                        }
                    }
                }
            };
        }

        var baseUrl = (cfg.Setting(ProviderSettingNames.BaseUrl) ?? DefaultBaseUrl).TrimEnd('/');
        var url = string.Format(MessagesPathFormat, baseUrl, cfg.Setting(ApiVersionSetting) ?? DefaultApiVersion, cfg.Setting(ProviderSettingNames.PhoneNumberId));
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, MediaTypeNames.Application.Json)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue(ProviderHttpValues.BearerScheme, cfg.Secret(ProviderSecretNames.AccessToken));

        var (response, body, failure) = await ProviderHttp.SendAsync(httpFactory, HttpClientName, request, ct);
        if (failure is not null) return failure;

        if (response!.IsSuccessStatusCode)
            return NotificationResult.Accepted(ProviderHttp.JsonString(body, Json.Messages, Json.First, Json.Id), (int)response.StatusCode);

        var code = ProviderHttp.JsonString(body, Json.Error, Json.Code);
        if (code is not null && RecipientErrors.Contains(code))
            return NotificationResult.RecipientRejected(ErrorCodePrefix + code, ProviderHttp.JsonString(body, Json.Error, Json.Message) ?? body, (int)response.StatusCode);
        if (code == InvalidTokenCode) return NotificationResult.ProviderFailure(ProviderMessages.MetaTokenInvalid, (int)response.StatusCode);
        return ClassifyHttpFailure(response.StatusCode, body, badRequestMeansRecipient: false);
    }
}
