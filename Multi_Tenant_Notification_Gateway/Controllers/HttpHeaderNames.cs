namespace Multi_Tenant_Notification_Gateway.Controllers;

/// <summary>Custom HTTP headers of the API.</summary>
public static class HttpHeaderNames
{
    public const string IdempotencyKey = "Idempotency-Key";
    public const string IdempotentReplayed = "Idempotent-Replayed";

    /// <summary>nginx: do not buffer a streaming response.</summary>
    public const string AccelBuffering = "X-Accel-Buffering";
}
