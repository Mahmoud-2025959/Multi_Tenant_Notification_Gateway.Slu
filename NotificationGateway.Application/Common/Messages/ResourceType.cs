namespace NotificationGateway.Application.Common;

/// <summary>Resources a <see cref="NotFoundException"/> can refer to. The name is part of the English message.</summary>
public enum ResourceType
{
    Tenant,
    Notification,
    Delivery,
    InboxItem,
    Template,
    Provider,
    ProviderConfiguration,
    RoutingRule,
    Quota,
    Webhook
}
