namespace NotificationGateway.Application.Common;

/// <summary>
/// Names accepted in <c>?sortBy=</c>. Each list endpoint whitelists a subset of them; nothing else can reach an ORDER BY.
/// </summary>
public static class SortFields
{
    public const string AttemptCount = "attemptCount";
    public const string Channel = "channel";
    public const string Code = "code";
    public const string Cost = "cost";
    public const string CreatedAt = "createdAt";
    public const string DeadLettered = "deadLettered";
    public const string Delivered = "delivered";
    public const string Deliveries = "deliveries";
    public const string DisplayName = "displayName";
    public const string Failed = "failed";
    public const string IsActive = "isActive";
    public const string IsEnabled = "isEnabled";
    public const string IsRead = "isRead";
    public const string Key = "key";
    public const string Language = "language";
    public const string Limit = "limit";
    public const string MaxAttempts = "maxAttempts";
    public const string Name = "name";
    public const string NotificationType = "notificationType";
    public const string Notifications = "notifications";
    public const string Order = "order";
    public const string Period = "period";
    public const string Priority = "priority";
    public const string ProviderKey = "providerKey";
    public const string Remaining = "remaining";
    public const string TemplateCode = "templateCode";
    public const string TenantCode = "tenantCode";
    public const string UpdatedAt = "updatedAt";
    public const string UsagePercent = "usagePercent";
    public const string Used = "used";
    public const string Version = "version";
}
