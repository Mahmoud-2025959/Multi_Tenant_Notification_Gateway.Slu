namespace NotificationGateway.Domain.Common;

/// <summary>Every business-rule message of the domain model. Codes are part of the API contract: do not rename them.</summary>
public static class DomainMessages
{
    public static class Tenant
    {
        public static readonly CatalogMessage CodeRequired = new("tenant.code_required", "Tenant code is required.");
        public static readonly CatalogMessage RateLimitInvalid = new("tenant.rate_limit_invalid", "RequestsPerMinute must be positive.");
    }

    public static class Notification
    {
        public static readonly CatalogMessage TypeRequired = new("notification.type_required", "Notification type is required.");
        public static readonly CatalogMessage TemplateRequired = new("notification.template_required", "Template code is required.");

        /// <summary>{0} = channel.</summary>
        public static readonly CatalogMessage DuplicateDelivery = new("notification.duplicate_delivery", "Channel {0} already added for this recipient.");
    }

    public static class Delivery
    {
        /// <summary>{0} = current status (same code for every refused transition).</summary>
        public static readonly CatalogMessage CannotStartProcessing = new("delivery.invalid_transition", "Cannot start processing from {0}.");
        public static readonly CatalogMessage CannotMarkUncertain = new("delivery.invalid_transition", "Cannot mark uncertain from {0}.");
        public static readonly CatalogMessage CannotDefer = new("delivery.invalid_transition", "Cannot defer from {0}.");
        public static readonly CatalogMessage CannotRequeue = new("delivery.invalid_transition", "Cannot requeue from {0}.");
        public static readonly CatalogMessage LeaseNotExpired = new("delivery.lease_not_expired", "Lease has not expired.");

        /// <summary>{0} = current status.</summary>
        public static readonly CatalogMessage NotProcessing = new("delivery.not_processing", "Delivery is {0}, expected Processing.");
    }

    public static class Attempt
    {
        public static readonly CatalogMessage NegativeUnits = new("attempt.units", "Billable units cannot be negative.");
        public static readonly CatalogMessage AlreadyCompleted = new("attempt.already_completed", "Attempt already completed.");
    }

    public static class Pricing
    {
        public static readonly CatalogMessage CostRequired = new("pricing.cost_required", "A currency was given without a cost per message.");
        public static readonly CatalogMessage Negative = new("pricing.negative", "Cost per message cannot be negative.");
        public static readonly CatalogMessage Precision = new("pricing.precision", "Cost per message supports at most 6 decimal places.");
        public static readonly CatalogMessage CurrencyRequired = new("pricing.currency_required", "Currency is required when a cost is set (e.g. EGP, USD).");
        public static readonly CatalogMessage CurrencyInvalid = new("pricing.currency_invalid", "Currency must be a 3-letter ISO 4217 code (e.g. EGP, USD).");
    }

    public static class Provider
    {
        public static readonly CatalogMessage KeyRequired = new("provider.key_required", "Provider key is required.");
        public static readonly CatalogMessage NameRequired = new("provider.name_required", "Configuration name is required.");
        public static readonly CatalogMessage SecretRequired = new("provider.secret_required", "Secret envelope is required.");
        public static readonly CatalogMessage NegativeOrder = new("assignment.order", "Order must be >= 0.");
    }

    public static class Channel
    {
        public static readonly CatalogMessage MaxAttempts = new("channel.max_attempts", "MaxAttempts must be between 1 and 20.");
        public static readonly CatalogMessage RetryDelay = new("channel.retry_delay", "Retry delays are invalid.");
        public static readonly CatalogMessage Timeout = new("channel.timeout", "Timeout must be between 1 and 120 seconds.");
    }

    public static class Routing
    {
        public static readonly CatalogMessage ChannelsRequired = new("routing.channels_required", "A routing rule needs at least one channel.");
    }

    public static class Template
    {
        public static readonly CatalogMessage CodeRequired = new("template.code_required", "Template code is required.");
        public static readonly CatalogMessage BodyRequired = new("template.body_required", "Template body is required.");
        public static readonly CatalogMessage InvalidVersion = new("template.version", "Version must be >= 1.");
    }

    public static class Preference
    {
        public static readonly CatalogMessage QuietHoursIncomplete = new("preference.quiet_hours", "Quiet hours need both a start and an end.");
        public static readonly CatalogMessage ChannelConflict = new("preference.conflict", "A channel cannot be both preferred and disabled.");
    }

    public static class Quota
    {
        public static readonly CatalogMessage NegativeLimit = new("quota.limit", "Quota limit must be >= 0.");

        /// <summary>{0} = amount the limit would be lowered by, {1} = current limit.</summary>
        public static readonly CatalogMessage LimitBelowZero = new("quota.limit_below_zero", "Lowering the limit by {0} would make it negative (current limit {1}).");
    }

    /// <summary>Status reasons written on a delivery by the domain itself (stored as text, English).</summary>
    public static class Reasons
    {
        public static readonly CatalogMessage WorkerStoppedInFlight =
            new("reason.worker_stopped", "Worker stopped while a provider call was in flight; outcome unknown.");

        public static readonly CatalogMessage RecoveredAfterLeaseExpired = new("reason.lease_recovered", "Recovered after worker lease expired.");
    }
}
