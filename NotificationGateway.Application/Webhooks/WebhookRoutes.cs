namespace NotificationGateway.Application.Webhooks;

/// <summary>Public callback URL shape, shared by the API route and the URL returned when a webhook is created.</summary>
public static class WebhookRoutes
{
    /// <summary>Route prefix of provider callbacks: <c>/api/webhooks/{providerKey}/{token}</c>.</summary>
    public const string Base = "api/webhooks";
}
