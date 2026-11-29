using NotificationGateway.Domain.Common;

namespace NotificationGateway.Application.Common;

/// <summary>
/// Every message the application layer produces: request errors, access errors, warnings returned to the caller, and the
/// status reasons stored on deliveries. Codes are part of the API contract: do not rename them. The Arabic text for each
/// code lives in the API's Arabic catalog, and a unit test fails if one is missing.
/// </summary>
public static class AppMessages
{
    public static class Validation
    {
        public static readonly CatalogMessage Failed = new("validation.failed", "One or more validation errors occurred.");

        /// <summary>{0} = field.</summary>
        public static readonly CatalogMessage Required = new("validation.required", "{0} is required.");

        /// <summary>{0} = field.</summary>
        public static readonly CatalogMessage TooLong = new("validation.too_long", "{0} is too long.");

        /// <summary>{0} = field, {1} = maximum length.</summary>
        public static readonly CatalogMessage MaxLength = new("validation.max_length", "{0} must be at most {1} characters.");

        /// <summary>{0} = field.</summary>
        public static readonly CatalogMessage JsonObjectRequired = new("validation.json_object", "{0} must be a JSON object.");

        /// <summary>{0} = time zone id.</summary>
        public static readonly CatalogMessage UnknownTimeZone = new("validation.time_zone", "Unknown time zone '{0}'.");
    }

    public static class NotFound
    {
        /// <summary>{0} = <see cref="ResourceType"/>, {1} = key.</summary>
        public static readonly CatalogMessage Resource = new("not_found", "{0} '{1}' was not found.");
    }

    public static class Access
    {
        public static readonly CatalogMessage SystemAdminOnly = new("access.system_admin_only", "System administrators only.");
        public static readonly CatalogMessage SharedTemplatesAdminOnly = new("access.shared_templates", "Only system administrators can create shared templates.");
        public static readonly CatalogMessage SharedProvidersAdminOnly = new("access.shared_providers", "Only system administrators can create shared provider configurations.");
        public static readonly CatalogMessage ReencryptAdminOnly = new("access.reencrypt", "Only system administrators can re-encrypt secrets.");
        public static readonly CatalogMessage UnknownTenant = new("access.unknown_tenant", "Unknown tenant.");
        public static readonly CatalogMessage NoTenant = new("access.no_tenant", "No tenant is associated with the current request.");
        public static readonly CatalogMessage NoUserId = new("access.no_user_id", "The token has no user id (sub).");
        public static readonly CatalogMessage TenantMismatch = new("access.tenant_mismatch", "The tenantId in the request does not match the authenticated tenant.");

        /// <summary>{0} = entity type.</summary>
        public static readonly CatalogMessage ForeignTenantWrite = new("access.foreign_write", "Refused to write {0} belonging to another tenant.");

        /// <summary>{0} = entity type.</summary>
        public static readonly CatalogMessage SharedRowWrite = new("access.shared_write", "Only system administrators can modify shared {0} rows.");
    }

    public static class Idempotency
    {
        public static readonly CatalogMessage KeyReused = new("idempotency.key_reused", "This Idempotency-Key was already used with a different request body.");
        public static readonly CatalogMessage Concurrent = new("idempotency.concurrent", "A request with this Idempotency-Key is being processed. Retry to get its result.");
        public static readonly CatalogMessage HeaderBodyMismatch = new("idempotency.header_mismatch", "Header and body idempotency keys differ.");
    }

    public static class Notifications
    {
        public static readonly CatalogMessage NoEnabledChannel =
            new("notification.no_channel", "No enabled channel matches this notification (check routing rules and channel settings).");

        /// <summary>{0} = template code, {1} = channel, {2} = requested language, {3} = tenant default language.</summary>
        public static readonly CatalogMessage TemplateNotFound =
            new("notification.template_missing", "No active template '{0}' for channel {1} (language {2} or {3}).");

        public static readonly CatalogMessage NoReachableRecipient =
            new("notification.no_reachable_recipient", "None of the recipients can be reached on the selected channels.");

        public static readonly CatalogMessage RecipientRequired = new("notification.recipient_required", "At least one recipient is required.");

        /// <summary>{0} = maximum.</summary>
        public static readonly CatalogMessage TooManyRecipients = new("notification.too_many_recipients", "At most {0} recipients per request.");

        public static readonly CatalogMessage RecipientAddressRequired =
            new("notification.recipient_address", "Every recipient needs a userId, email, phone or deviceToken.");
    }

    public static class Templates
    {
        /// <summary>{0} = template code, {1} = channel, {2} = language, {3} = missing names.</summary>
        public static readonly CatalogMessage MissingValues = new("template.missing_values", "Template {0} ({1}/{2}) is missing values for: {3}.");
    }

    public static class Quotas
    {
        /// <summary>{0} = period, {1} = scope (channel or <see cref="Phrases.AllChannels"/>), {2} = limit, {3} = deliveries.</summary>
        public static readonly CatalogMessage Exceeded = new("quota_exceeded", "{0} quota for {1} ({2}) would be exceeded by {3} deliveries.");

        public static readonly CatalogMessage AdjustExactlyOne = new("quota.adjust_one", "Give exactly one of Limit or AdjustBy.");
        public static readonly CatalogMessage AdjustByZero = new("quota.adjust_zero", "AdjustBy cannot be 0.");
    }

    public static class Providers
    {
        /// <summary>{0} = provider key.</summary>
        public static readonly CatalogMessage Unknown = new("provider.unknown", "Unknown provider '{0}'.");

        /// <summary>{0} = provider key.</summary>
        public static readonly CatalogMessage DisabledByPlatform = new("provider.disabled", "Provider '{0}' is disabled by the platform.");

        public static readonly CatalogMessage DuplicateInChain = new("provider.chain_duplicate", "A configuration can appear only once in the chain.");

        /// <summary>{0} = configuration id, {1} = its channel, {2} = chain channel.</summary>
        public static readonly CatalogMessage WrongChannel = new("provider.chain_channel", "Configuration {0} is for {1}, not {2}.");

        /// <summary>{0} = configuration id.</summary>
        public static readonly CatalogMessage Inactive = new("provider.chain_inactive", "Configuration {0} is inactive.");

        /// <summary>{0} = setting name.</summary>
        public static readonly CatalogMessage SettingRequired = new("provider.setting_required", "Setting '{0}' is required.");

        /// <summary>{0} = secret name.</summary>
        public static readonly CatalogMessage SecretRequired = new("provider.secret_missing", "Secret '{0}' is required.");

        /// <summary>{0} and {1} = secret names.</summary>
        public static readonly CatalogMessage SecretsTogether = new("provider.secrets_together", "Secrets '{0}' and '{1}' must be provided together.");

        /// <summary>{0} and {1} = setting names.</summary>
        public static readonly CatalogMessage EitherSettingRequired = new("provider.setting_either", "Either setting '{0}' or '{1}' is required.");

        /// <summary>{0} = setting name.</summary>
        public static readonly CatalogMessage SettingMustBeUrl = new("provider.setting_url", "Setting '{0}' must be an absolute URL.");

        /// <summary>{0} = setting name.</summary>
        public static readonly CatalogMessage SettingMustBeHttpsUrl = new("provider.setting_https", "Setting '{0}' must be an https URL.");

        /// <summary>{0} = setting name.</summary>
        public static readonly CatalogMessage SettingMustBeNumber = new("provider.setting_number", "Setting '{0}' must be a number.");

        /// <summary>{0} = setting name, {1} = allowed values.</summary>
        public static readonly CatalogMessage SettingAllowedValues = new("provider.setting_values", "Setting '{0}' must be one of: {1}.");

        /// <summary>{0} = setting name.</summary>
        public static readonly CatalogMessage EndpointNotAbsolute = new("endpoint.not_absolute", "'{0}' is not an absolute URL.");

        /// <summary>{0} = setting name.</summary>
        public static readonly CatalogMessage EndpointNotHttps = new("endpoint.not_https", "'{0}' must use https.");

        /// <summary>{0} = setting name.</summary>
        public static readonly CatalogMessage EndpointHasCredentials = new("endpoint.credentials", "'{0}' must not contain credentials.");

        /// <summary>{0} = setting name, {1} = host.</summary>
        public static readonly CatalogMessage EndpointUnresolvable = new("endpoint.unresolvable", "'{0}': host '{1}' cannot be resolved.");

        /// <summary>{0} = setting name, {1} = host.</summary>
        public static readonly CatalogMessage EndpointPrivate =
            new("endpoint.private", "'{0}': host '{1}' resolves to a private or reserved address, which is not allowed.");

        /// <summary>{0} = provider key (startup error).</summary>
        public static readonly CatalogMessage RegisteredTwice = new("provider.registered_twice", "Provider key '{0}' is registered twice.");

        /// <summary>{0} = provider key.</summary>
        public static readonly CatalogMessage NoAdapter = new("provider.no_adapter", "No adapter registered for provider '{0}'.");
    }

    public static class Webhooks
    {
        public static readonly CatalogMessage InvalidSignature = new("invalid_signature", "Invalid webhook signature.");

        /// <summary>{0} = provider key.</summary>
        public static readonly CatalogMessage NoReceipts = new("webhook.no_receipts", "Provider '{0}' does not send delivery receipts.");
    }

    public static class Tenants
    {
        /// <summary>{0} = tenant code.</summary>
        public static readonly CatalogMessage CodeTaken = new("tenant.code_taken", "Tenant code '{0}' already exists.");
    }

    public static class Reports
    {
        public static readonly CatalogMessage RangeOrder = new("report.range_order", "'from' must be before 'to'.");
        public static readonly CatalogMessage RangeTooLong = new("report.range_too_long", "The range is limited to one year.");

        /// <summary>{0} = number of messages.</summary>
        public static readonly CatalogMessage UnpricedNote =
            new("report.note_unpriced", "{0} accepted message(s) have no price configured; their cost is unknown and is NOT included in the totals.");

        /// <summary>{0} = number of messages.</summary>
        public static readonly CatalogMessage ListPriceNote =
            new("report.note_list_price", "{0} message(s) were sent before per-message cost tracking and are priced at today's catalog price.");

        public static readonly CatalogMessage UncertainNote =
            new("report.note_uncertain", "PossibleExtraCost covers messages whose outcome is uncertain (timeout after sending); the provider may have billed them.");

        public static readonly CatalogMessage CurrenciesNote =
            new("report.note_currencies", "Totals are shown per currency; amounts in different currencies are not added together.");
    }

    /// <summary>Non-blocking notes returned in <c>SendNotificationResponse.Warnings</c>.</summary>
    public static class Warnings
    {
        /// <summary>{0} = channel.</summary>
        public static readonly CatalogMessage ChannelSkipped = new("warning.channel_skipped", "Channel {0} is not enabled for this tenant and was skipped.");

        /// <summary>{0} = recipient, {1} = channel.</summary>
        public static readonly CatalogMessage RecipientNoAddress = new("warning.recipient_no_address", "Recipient {0} has no address for {1}; skipped.");

        /// <summary>{0} = period, {1} = scope, {2} = deliveries, {3} = next period start (UTC).</summary>
        public static readonly CatalogMessage QuotaDeferred = new("warning.quota_deferred", "{0} quota for {1} exhausted; {2} deliveries deferred until {3:u}.");
    }

    /// <summary>Words used as message arguments.</summary>
    public static class Phrases
    {
        public static readonly CatalogMessage AllChannels = new("phrase.all_channels", "all channels");
        public static readonly CatalogMessage OutcomeUnknown = new("phrase.outcome_unknown", "outcome unknown");
        public static readonly CatalogMessage DeviceRecipient = new("phrase.device_recipient", "(device)");
    }

    /// <summary>Status reasons stored on deliveries and attempts (English text, kept for operators and history).</summary>
    public static class Reasons
    {
        public static readonly CatalogMessage TenantInactive = new("reason.tenant_inactive", "Tenant is inactive.");

        /// <summary>{0} = channel.</summary>
        public static readonly CatalogMessage ChannelDisabled = new("reason.channel_disabled", "Channel {0} is disabled for the tenant.");

        /// <summary>{0} = channel.</summary>
        public static readonly CatalogMessage NoActiveProvider = new("reason.no_provider", "No active provider is configured for {0}.");

        /// <summary>{0} = max attempts, {1} = last error.</summary>
        public static readonly CatalogMessage MaxAttemptsReached = new("reason.max_attempts", "Max attempts ({0}) reached. Last error: {1}");

        public static readonly CatalogMessage AllProvidersSkipped = new("reason.all_skipped", "All providers were skipped (circuit open).");

        /// <summary>{0} = provider key, {1} = open-until time.</summary>
        public static readonly CatalogMessage CircuitOpen = new("circuit_open", "Provider {0} skipped: circuit open until {1:u}.");

        /// <summary>{0} = provider key, {1} = error code, {2} = error message.</summary>
        public static readonly CatalogMessage ProviderError = new("reason.provider_error", "{0}: {1} {2}");

        /// <summary>{0} = provider key.</summary>
        public static readonly CatalogMessage UncertainRetrySameKey =
            new("reason.uncertain_retry", "{0}: uncertain result, will retry with the same idempotency key.");

        /// <summary>{0} = provider key, {1} = provider message or <see cref="Phrases.OutcomeUnknown"/>.</summary>
        public static readonly CatalogMessage UncertainNoFailover = new("reason.uncertain", "{0}: {1}. Not failing over to avoid duplicates.");

        public static readonly CatalogMessage UserOptedOut = new("reason.opted_out", "User opted out of this channel or notification type.");

        /// <summary>{0} = preferred channels.</summary>
        public static readonly CatalogMessage UserPrefersOtherChannels = new("reason.preferred_channels", "User prefers {0} for this notification.");

        /// <summary>{0} = resume time (UTC).</summary>
        public static readonly CatalogMessage QuietHours = new("reason.quiet_hours", "Deferred by the user's quiet hours until {0:u}.");

        /// <summary>{0} = period, {1} = scope.</summary>
        public static readonly CatalogMessage QuotaExhausted = new("reason.quota_deferred", "Deferred: {0} quota for {1} exhausted.");

        public static readonly CatalogMessage SecretsUnreadable = new("secret_unreadable", "Provider secrets could not be decrypted.");

        /// <summary>{0} = provider, {1} = timeout seconds, {2} = elapsed milliseconds.</summary>
        public static readonly CatalogMessage ProviderTimeout = new("timeout", "No response from {0} within {1}s ({2} ms).");

        public static readonly CatalogMessage WorkerCrashed = new("worker_crashed", "Worker stopped during the provider call.");

        public static readonly CatalogMessage ProviderReportedUndeliverable =
            new("reason.undeliverable", "Provider reported the message as undeliverable.");

        /// <summary>{0} = exception type, {1} = exception message.</summary>
        public static readonly CatalogMessage AdapterException = new("adapter_exception", "{0}: {1}");
    }
}
