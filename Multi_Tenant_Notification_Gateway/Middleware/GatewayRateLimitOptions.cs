namespace Multi_Tenant_Notification_Gateway.Middleware;

/// <summary>Rate-limit numbers, bound from the "RateLimiting" configuration section (all values have safe defaults).</summary>
public sealed class GatewayRateLimitOptions
{
    public const string SectionName = "RateLimiting";

    /// <summary>Used when a request has no resolved tenant (the tenant's own RequestsPerMinute wins otherwise).</summary>
    public int DefaultRequestsPerMinute { get; set; } = 60;

    /// <summary>Anonymous provider callbacks, per caller IP.</summary>
    public int WebhookRequestsPerMinutePerIp { get; set; } = 600;
}
