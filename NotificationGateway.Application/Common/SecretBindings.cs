namespace NotificationGateway.Application.Common;

/// <summary>
/// Associated data bound into each encrypted secret envelope, so an envelope copied to another row fails to decrypt.
/// Changing a prefix makes existing envelopes unreadable.
/// </summary>
public static class SecretBindings
{
    public const string ProviderConfigPrefix = "provider-config:";
    public const string WebhookPrefix = "webhook:";

    public static string ProviderConfig(Guid configurationId) => $"{ProviderConfigPrefix}{configurationId:N}";
    public static string Webhook(Guid webhookId) => $"{WebhookPrefix}{webhookId:N}";
}
