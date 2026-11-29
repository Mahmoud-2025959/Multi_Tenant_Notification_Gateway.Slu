using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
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
    public const string HttpClientName = "sendgrid";
    public override string ProviderName => Key;
    public override NotificationChannel Channel => NotificationChannel.Email;
    public override ProviderDescriptor Descriptor { get; } = new("SendGrid",
        ProviderCapabilities.DeliveryReceipts | ProviderCapabilities.SenderIdentity, Array.Empty<string>(), new[] { "apiKey" });

    protected override IEnumerable<string> ValidateMore(JsonElement settings, IReadOnlyDictionary<string, string> secrets)
    {
        if (settings.TryGetProperty("baseUrl", out var url) && !IsHttpsUrl(url.GetString()))
            yield return "Setting 'baseUrl' must be an absolute https URL.";
    }

    public override async Task<NotificationResult> SendAsync(NotificationMessage message, CancellationToken ct)
    {
        var cfg = message.Configuration;
        var from = cfg.SenderIdentity ?? cfg.Setting("from");
        if (string.IsNullOrWhiteSpace(from)) return NotificationResult.ProviderFailure("no_sender", "No From address configured.");
        if (string.IsNullOrWhiteSpace(message.Address)) return NotificationResult.RecipientRejected("no_address", "Missing e-mail address.");

        var payload = new
        {
            personalizations = new[]
            {
                new { to = new[] { new { email = message.Address } }, custom_args = new { delivery_id = message.DeliveryId.ToString() } }
            },
            from = new { email = from },
            subject = message.Subject ?? string.Empty,
            content = new[] { new { type = "text/html", value = message.Body } }
        };

        var baseUrl = cfg.Setting("baseUrl") ?? "https://api.sendgrid.com";
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl.TrimEnd('/')}/v3/mail/send")
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", cfg.Secret("apiKey"));

        var requestSent = false;
        try
        {
            var client = httpFactory.CreateClient(HttpClientName);
            requestSent = true;
            using var response = await client.SendAsync(request, ct);
            if (response.IsSuccessStatusCode)
            {
                var id = response.Headers.TryGetValues("X-Message-Id", out var values) ? values.FirstOrDefault() : null;
                return NotificationResult.Accepted(id, (int)response.StatusCode);
            }
            var body = await response.Content.ReadAsStringAsync(ct);
            return ClassifyHttpFailure(response.StatusCode, body, badRequestMeansRecipient: true);
        }
        catch (OperationCanceledException) { throw; }
        catch (HttpRequestException ex) when (ex.InnerException is SocketException)
        {
            return NotificationResult.Transient("connect_failed", ex.Message);   // never reached SendGrid
        }
        catch (HttpRequestException ex) when (requestSent)
        {
            return NotificationResult.Uncertain("connection_lost", ex.Message);
        }
    }
}
