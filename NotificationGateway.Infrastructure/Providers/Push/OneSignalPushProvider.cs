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
/// OneSignal push (REST API). Settings: appId, baseUrl (optional, https). Secrets: restApiKey.
/// The recipient's deviceToken is used as the OneSignal subscription id. OneSignal de-duplicates on "idempotency_key"
/// for 30 days, so an uncertain result can be retried on the same provider without a duplicate push (IdempotencyKey).
/// </summary>
public sealed class OneSignalPushProvider(IHttpClientFactory httpFactory) : ProviderBase
{
    public const string Key = "onesignal";
    public const string HttpClientName = "onesignal";
    public override string ProviderName => Key;
    public override NotificationChannel Channel => NotificationChannel.Push;
    public override ProviderDescriptor Descriptor { get; } = new("OneSignal push",
        ProviderCapabilities.IdempotencyKey, new[] { "appId" }, new[] { "restApiKey" });

    public override async Task<NotificationResult> SendAsync(NotificationMessage message, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(message.Address))
            return NotificationResult.RecipientRejected("no_device", "Recipient has no device token.");

        var cfg = message.Configuration;
        var lang = ProviderHttp.LooksArabic(message.Body) ? "ar" : "en";
        var payload = new Dictionary<string, object?>
        {
            ["app_id"] = cfg.Setting("appId"),
            ["include_subscription_ids"] = new[] { message.Address },
            ["target_channel"] = "push",
            ["headings"] = new Dictionary<string, string> { ["en"] = message.Subject ?? message.NotificationType, [lang] = message.Subject ?? message.NotificationType },
            ["contents"] = new Dictionary<string, string> { ["en"] = message.Body, [lang] = message.Body },
            ["idempotency_key"] = message.DeliveryId.ToString(),
            ["priority"] = message.Priority >= NotificationPriority.High ? 10 : 5
        };

        var baseUrl = cfg.Setting("baseUrl") ?? "https://api.onesignal.com";
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl.TrimEnd('/')}/notifications")
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };
        request.Headers.TryAddWithoutValidation("Authorization", $"Key {cfg.Secret("restApiKey")}");

        var (response, body, failure) = await ProviderHttp.SendAsync(httpFactory, HttpClientName, request, ct);
        if (failure is not null) return failure;
        if (!response!.IsSuccessStatusCode) return ClassifyHttpFailure(response.StatusCode, body, badRequestMeansRecipient: false);

        // 200 with an empty id means "no subscribed recipient" for this subscription id.
        var id = ProviderHttp.JsonString(body, "id");
        return string.IsNullOrEmpty(id)
            ? NotificationResult.RecipientRejected("not_subscribed", body.Length > 300 ? body[..300] : body, (int)response.StatusCode)
            : NotificationResult.Accepted(id, (int)response.StatusCode);
    }
}
