namespace NotificationGateway.Infrastructure.Persistence.Configurations;

/// <summary>Table names, column types and index names of the SQL Server schema (changing one needs a migration).</summary>
public static class DbSchema
{
    public const string MaxText = "nvarchar(max)";

    public static class Tables
    {
        public const string Tenants = "Tenants";
        public const string Notifications = "Notifications";
        public const string NotificationRecipients = "NotificationRecipients";
        public const string NotificationDeliveries = "NotificationDeliveries";
        public const string NotificationDeliveryAttempts = "NotificationDeliveryAttempts";
        public const string NotificationTemplates = "NotificationTemplates";
        public const string NotificationRoutingRules = "NotificationRoutingRules";
        public const string NotificationUserPreferences = "NotificationUserPreferences";
        public const string NotificationQuotas = "NotificationQuotas";
        public const string NotificationQuotaUsages = "NotificationQuotaUsages";
        public const string NotificationProviders = "NotificationProviders";
        public const string NotificationWebhooks = "NotificationWebhooks";
        public const string TenantProviderConfigurations = "TenantProviderConfigurations";
        public const string TenantChannelSettings = "TenantChannelSettings";
        public const string ChannelProviderAssignments = "ChannelProviderAssignments";
        public const string ProviderHealth = "ProviderHealth";
        public const string InAppNotifications = "InAppNotifications";
        public const string ProcessedWebhookEvents = "ProcessedWebhookEvents";
        public const string OutboxMessages = "OutboxMessages";
        public const string AuditLogs = "AuditLogs";
    }

    public static class Indexes
    {
        public const string OutboxPending = "IX_Outbox_Pending";
        public const string DeliveriesDue = "IX_Deliveries_Due";
        public const string DeliveriesLease = "IX_Deliveries_Lease";
        public const string DeliveriesProviderMessage = "IX_Deliveries_ProviderMessage";
    }

    public static class Filters
    {
        public const string IdempotencyKeyNotNull = "[IdempotencyKey] IS NOT NULL";
        public const string NotProcessed = "[ProcessedAt] IS NULL";
        public const string ProviderMessageIdNotNull = "[ProviderMessageId] IS NOT NULL";
    }
}
