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
    public const string HttpClientName = "meta";
    public override string ProviderName => Key;
    public override NotificationChannel Channel => NotificationChannel.WhatsApp;
    public override ProviderDescriptor Descriptor { get; } = new("WhatsApp Business Cloud API (Meta)",
        ProviderCapabilities.DeliveryReceipts, new[] { "phoneNumberId" }, new[] { "accessToken" });

    // Meta error codes that mean "this recipient cannot get this message" (another provider would fail the same way).
    private static readonly HashSet<string> RecipientErrors = new() { "131026", "131030", "131051", "131047", "100" };

    protected override IEnumerable<string> ValidateMore(JsonElement settings, IReadOnlyDictionary<string, string> secrets)
    {
        if (ProviderHttp.StringSetting(settings, "messageType") is { } type && type is not ("template" or "text"))
            yield return "Setting 'messageType' must be 'template' or 'text'.";
        if (ProviderHttp.StringSetting(settings, "baseUrl") is { } url && !IsHttpsUrl(url))
            yield return "Setting 'baseUrl' must be an https URL.";
    }

    public override async Task<NotificationResult> SendAsync(NotificationMessage message, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(message.Address))
            return NotificationResult.RecipientRejected("no_phone", "Recipient has no phone number.");

        var cfg = message.Configuration;
        var to = message.Address.Replace("+", string.Empty).Trim();
        var language = cfg.Setting("languageCode") ?? (ProviderHttp.LooksArabic(message.Body) ? "ar" : "en");

        object payload;
        if ((cfg.Setting("messageType") ?? "template") == "text")
        {
            payload = new { messaging_product = "whatsapp", recipient_type = "individual", to, type = "text", text = new { body = message.Body } };
        }
        else
        {
            var templateName = message.Subject ?? cfg.Setting("templateName");
            if (string.IsNullOrWhiteSpace(templateName))
                return NotificationResult.ProviderFailure("no_template", "No WhatsApp template name (template subject or 'templateName' setting).");

            payload = new
            {
                messaging_product = "whatsapp",
                recipient_type = "individual",
                to,
                type = "template",
                template = new
                {
                    name = templateName,
                    language = new { code = language },
                    components = new[]
                    {
                        new { type = "body", parameters = ProviderHttp.Lines(message.Body).Select(p => new { type = "text", text = p }).ToArray() }
                    }
                }
            };
        }

        var baseUrl = cfg.Setting("baseUrl") ?? "https://graph.facebook.com";
        using var request = new HttpRequestMessage(HttpMethod.Post,
            $"{baseUrl.TrimEnd('/')}/{cfg.Setting("apiVersion") ?? "v20.0"}/{cfg.Setting("phoneNumberId")}/messages")
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", cfg.Secret("accessToken"));

        var (response, body, failure) = await ProviderHttp.SendAsync(httpFactory, HttpClientName, request, ct);
        if (failure is not null) return failure;

        if (response!.IsSuccessStatusCode)
            return NotificationResult.Accepted(ProviderHttp.JsonString(body, "messages", "0", "id"), (int)response.StatusCode);

        var code = ProviderHttp.JsonString(body, "error", "code");
        if (code is not null && RecipientErrors.Contains(code))
            return NotificationResult.RecipientRejected($"meta_{code}", ProviderHttp.JsonString(body, "error", "message") ?? body, (int)response.StatusCode);
        if (code == "190") return NotificationResult.ProviderFailure("meta_token_invalid", "Access token expired or invalid.", (int)response.StatusCode);
        return ClassifyHttpFailure(response.StatusCode, body, badRequestMeansRecipient: false);
    }
}
