using System.Net.Http.Headers;
using System.Net.Mime;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using NotificationGateway.Application.Common;
using NotificationGateway.Application.Providers;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Infrastructure.Providers;

/// <summary>
/// SendGrid v3 Mail Send over HTTPS (no SDK, so the adapter is fully testable with a fake HttpMessageHandler).
/// Settings: from (or SenderIdentity), optional baseUrl (https only). Secrets: apiKey.
/// </summary>
public sealed class SendGridProvider(IHttpClientFactory httpFactory) : ProviderBase
{
    public const string Key = "sendgrid";
    public const string DisplayName = "SendGrid";
    public const string HttpClientName = "sendgrid";
    public const string DefaultBaseUrl = "https://api.sendgrid.com";
    public const string MailSendPath = "/v3/mail/send";

    /// <summary>Response header with SendGrid's message id (used to match receipts).</summary>
    public const string MessageIdHeader = "X-Message-Id";

    public override string ProviderName => Key;
    public override NotificationChannel Channel => NotificationChannel.Email;
    public override ProviderDescriptor Descriptor { get; } = new(DisplayName,
        ProviderCapabilities.DeliveryReceipts | ProviderCapabilities.SenderIdentity, Array.Empty<string>(), new[] { ProviderSecretNames.ApiKey });

    protected override IEnumerable<ValidationError> ValidateMore(JsonElement settings, IReadOnlyDictionary<string, string> secrets)
    {
        if (settings.TryGetProperty(ProviderSettingNames.BaseUrl, out var url) && !IsHttpsUrl(url.GetString()))
            yield return Invalid(AppMessages.Providers.SettingMustBeHttpsUrl, ProviderSettingNames.BaseUrl);
    }

    public override async Task<NotificationResult> SendAsync(NotificationMessage message, CancellationToken ct)
    {
        var cfg = message.Configuration;
        var from = cfg.SenderIdentity ?? cfg.Setting(ProviderSettingNames.From);
        if (string.IsNullOrWhiteSpace(from)) return NotificationResult.ProviderFailure(ProviderMessages.NoSender);
        if (string.IsNullOrWhiteSpace(message.Address)) return NotificationResult.RecipientRejected(ProviderMessages.NoEmail);

        var payload = new
        {
            personalizations = new[]
            {
                new { to = new[] { new { email = message.Address } }, custom_args = new { delivery_id = message.DeliveryId.ToString() } }
            },
            from = new { email = from },
            subject = message.Subject ?? string.Empty,
            content = new[] { new { type = MediaTypeNames.Text.Html, value = message.Body } }
        };

        var baseUrl = cfg.Setting(ProviderSettingNames.BaseUrl) ?? DefaultBaseUrl;
        using var request = new HttpRequestMessage(HttpMethod.Post, baseUrl.TrimEnd('/') + MailSendPath)
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, MediaTypeNames.Application.Json)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue(ProviderHttpValues.BearerScheme, cfg.Secret(ProviderSecretNames.ApiKey));

        var requestSent = false;
        try
        {
            var client = httpFactory.CreateClient(HttpClientName);
            requestSent = true;
            using var response = await client.SendAsync(request, ct);
            if (response.IsSuccessStatusCode)
            {
                var id = response.Headers.TryGetValues(MessageIdHeader, out var values) ? values.FirstOrDefault() : null;
                return NotificationResult.Accepted(id, (int)response.StatusCode);
            }
            var body = await response.Content.ReadAsStringAsync(ct);
            return ClassifyHttpFailure(response.StatusCode, body, badRequestMeansRecipient: true);
        }
        catch (OperationCanceledException) { throw; }
        catch (HttpRequestException ex) when (ex.InnerException is SocketException)
        {
            return NotificationResult.Transient(ProviderErrorCodes.ConnectFailed, ex.Message);   // never reached SendGrid
        }
        catch (HttpRequestException ex) when (requestSent)
        {
            return NotificationResult.Uncertain(ProviderErrorCodes.ConnectionLost, ex.Message);
        }
    }
}
