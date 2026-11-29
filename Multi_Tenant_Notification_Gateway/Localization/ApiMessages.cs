using NotificationGateway.Domain.Common;

namespace Multi_Tenant_Notification_Gateway.Localization;

/// <summary>Messages written by the HTTP layer itself (problem titles, auth, tenant resolution, rate limits).</summary>
public static class ApiMessages
{
    /// <summary>Problem titles, one per kind of failure.</summary>
    public static class Titles
    {
        public static readonly CatalogMessage Validation = new("title.validation", "Validation failed");
        public static readonly CatalogMessage BusinessRule = new("title.business", "Business rule violated");
        public static readonly CatalogMessage NotFound = new("title.not_found", "Not found");
        public static readonly CatalogMessage Forbidden = new("title.forbidden", "Forbidden");
        public static readonly CatalogMessage TenantAccessDenied = new("title.tenant_denied", "Tenant access denied");
        public static readonly CatalogMessage InvalidSignature = new("title.invalid_signature", "Invalid signature");
        public static readonly CatalogMessage Conflict = new("title.conflict", "Conflict");
        public static readonly CatalogMessage QuotaExceeded = new("title.quota", "Quota exceeded");
        public static readonly CatalogMessage Unexpected = new("title.unexpected", "Unexpected error");
        public static readonly CatalogMessage RateLimited = new("title.rate_limit", "Rate limit exceeded");
        public static readonly CatalogMessage Unauthorized = new("title.unauthorized", "Unauthorized");
        public static readonly CatalogMessage InvalidUtf8 = new("title.invalid_utf8", "Body is not valid UTF-8");
    }

    public static class Auth
    {
        public static readonly CatalogMessage Required = new("auth.required", "Authentication is required.");
        public static readonly CatalogMessage RoleForbidden = new("auth.role_forbidden", "Your role does not allow this action.");
        public static readonly CatalogMessage SigningKeyMissing = new("auth.signing_key", "Jwt:SigningKey must be configured (at least 32 characters).");
    }

    public static class Tenancy
    {
        public static readonly CatalogMessage UnknownOrInactive = new("tenant.unknown_or_inactive", "Tenant is unknown or inactive.");
        public static readonly CatalogMessage AdminHeaderNotFound = new("tenant.header_not_found", "Tenant in X-Tenant-Id was not found.");
        public static readonly CatalogMessage OwnTenantOnly = new("tenant.own_only", "You can only access your own tenant.");
        public static readonly CatalogMessage NotInToken = new("tenant.not_in_token", "The token is not associated with a tenant.");
        public static readonly CatalogMessage Inactive = new("tenant.inactive", "Tenant is inactive.");
    }

    public static class RateLimits
    {
        public static readonly CatalogMessage Tenant = new("rate.tenant", "Too many requests for this tenant. Retry later.");
        public static readonly CatalogMessage Webhook = new("rate.webhook", "Too many requests. Retry later.");
    }

    public static readonly CatalogMessage Concurrency =
        new("concurrency", "The data was changed by another request at the same time. Reload it and try again.");
}
