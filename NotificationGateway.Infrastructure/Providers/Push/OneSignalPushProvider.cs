using System.Net.Mime;
using System.Text;
using System.Text.Json;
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
    public const string DisplayName = "OneSignal push";
    public const string HttpClientName = "onesignal";
    public const string DefaultBaseUrl = "https://api.onesignal.com";
    public const string NotificationsPath = "/notifications";
    public const string RestApiKeySecret = "restApiKey";
    private const string AuthorizationHeader = "Authorization";
    private const string AuthorizationFormat = "Key {0}";
    private const int HighPriority = 10;
    private const int NormalPriority = 5;
    private const int MaxErrorLength = 300;

    /// <summary>Fields of the OneSignal create-notification payload.</summary>
    private static class Payload
    {
        public const string AppId = "app_id";
        public const string SubscriptionIds = "include_subscription_ids";
        public const string TargetChannel = "target_channel";
        public const string Headings = "headings";
        public const string Contents = "contents";
        public const string IdempotencyKey = "idempotency_key";
        public const string Priority = "priority";
        public const string PushChannel = "push";
        public const string IdField = "id";
        public const string English = "en";
        public const string Arabic = "ar";
    }

    public override string ProviderName => Key;
    public override NotificationChannel Channel => NotificationChannel.Push;
    public override ProviderDescriptor Descriptor { get; } = new(DisplayName,
        ProviderCapabilities.IdempotencyKey, new[] { ProviderSettingNames.AppId }, new[] { RestApiKeySecret });

    public override async Task<NotificationResult> SendAsync(NotificationMessage message, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(message.Address))
            return NotificationResult.RecipientRejected(ProviderMessages.NoDevice);

        var cfg = message.Configuration;
        var language = ProviderHttp.LooksArabic(message.Body) ? Payload.Arabic : Payload.English;
        var heading = message.Subject ?? message.NotificationType;
        var payload = new Dictionary<string, object?>
        {
            [Payload.AppId] = cfg.Setting(ProviderSettingNames.AppId),
            [Payload.SubscriptionIds] = new[] { message.Address },
            [Payload.TargetChannel] = Payload.PushChannel,
            [Payload.Headings] = new Dictionary<string, string> { [Payload.English] = heading, [language] = heading },
            [Payload.Contents] = new Dictionary<string, string> { [Payload.English] = message.Body, [language] = message.Body },
            [Payload.IdempotencyKey] = message.DeliveryId.ToString(),
            [Payload.Priority] = message.Priority >= NotificationPriority.High ? HighPriority : NormalPriority
        };

        var baseUrl = cfg.Setting(ProviderSettingNames.BaseUrl) ?? DefaultBaseUrl;
        using var request = new HttpRequestMessage(HttpMethod.Post, baseUrl.TrimEnd('/') + NotificationsPath)
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, MediaTypeNames.Application.Json)
        };
        request.Headers.TryAddWithoutValidation(AuthorizationHeader, string.Format(AuthorizationFormat, cfg.Secret(RestApiKeySecret)));

        var (response, body, failure) = await ProviderHttp.SendAsync(httpFactory, HttpClientName, request, ct);
        if (failure is not null) return failure;
        if (!response!.IsSuccessStatusCode) return ClassifyHttpFailure(response.StatusCode, body, badRequestMeansRecipient: false);

        // 200 with an empty id means "no subscribed recipient" for this subscription id.
        var id = ProviderHttp.JsonString(body, Payload.IdField);
        return string.IsNullOrEmpty(id)
            ? NotificationResult.RecipientRejected(ProviderErrorCodes.NotSubscribed, body.Length > MaxErrorLength ? body[..MaxErrorLength] : body, (int)response.StatusCode)
            : NotificationResult.Accepted(id, (int)response.StatusCode);
    }
}
