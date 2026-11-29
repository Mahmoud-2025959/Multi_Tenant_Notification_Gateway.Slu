using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Multi_Tenant_Notification_Gateway.Middleware;

/// <summary>
/// Per-tenant rate limit on the send API (Tenant.RequestsPerMinute). Separate from quotas: rate limits protect the
/// gateway from bursts, quotas cap how many deliveries a tenant may consume per day/month.
/// One noisy tenant cannot starve the others because every tenant has its own partition.
/// Note: limits are per API instance; with N instances the effective limit is N × RequestsPerMinute (documented).
/// </summary>
public static class RateLimitSetup
{
    public const string TenantSendPolicy = "tenant-send";
    public const string WebhookPolicy = "webhooks";
    public static IServiceCollection AddGatewayRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<GatewayRateLimitOptions>(configuration.GetSection(GatewayRateLimitOptions.SectionName));
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (ctx, ct) =>
            {
                if (ctx.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                    ctx.HttpContext.Response.Headers.RetryAfter = ((int)retryAfter.TotalSeconds).ToString();
                var isWebhook = ctx.HttpContext.Request.Path.StartsWithSegments("/api/webhooks");
                await ctx.HttpContext.Response.WriteAsJsonAsync(new ProblemDetails
                {
                    Status = 429,
                    Title = Multi_Tenant_Notification_Gateway.Localization.ApiMessages.Title("Rate limit exceeded"),
                    Detail = Multi_Tenant_Notification_Gateway.Localization.ApiMessages.Translate(isWebhook ? "Too many requests. Retry later." : "Too many requests for this tenant. Retry later.")
                }, cancellationToken: ct);
            };

            options.AddPolicy(TenantSendPolicy, httpContext =>
            {
                var tenant = httpContext.Items[TenantResolutionMiddleware.TenantItemKey] as TenantSnapshot;
                var key = tenant is null ? "anonymous" : $"{tenant.Id:N}:{tenant.RequestsPerMinute}";
                var limit = tenant?.RequestsPerMinute ?? LimitsOf(httpContext).DefaultRequestsPerMinute;

                return RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = limit,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                    AutoReplenishment = true
                });
            });

            // Public provider callbacks: anonymous, so they are limited per caller IP to blunt floods and token guessing.
            options.AddPolicy(WebhookPolicy, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = LimitsOf(httpContext).WebhookRequestsPerMinutePerIp,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0,
                        AutoReplenishment = true
                    }));
        });
        return services;
    }

    private static GatewayRateLimitOptions LimitsOf(HttpContext httpContext) =>
        httpContext.RequestServices.GetRequiredService<IOptions<GatewayRateLimitOptions>>().Value;
}
