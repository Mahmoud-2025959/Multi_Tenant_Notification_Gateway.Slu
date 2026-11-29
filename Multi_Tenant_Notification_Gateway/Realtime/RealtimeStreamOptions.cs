namespace Multi_Tenant_Notification_Gateway.Realtime;

/// <summary>SSE stream tuning, bound from the "Realtime:Stream" configuration section (all values have safe defaults).</summary>
public sealed class RealtimeStreamOptions
{
    public const string SectionName = "Realtime:Stream";

    /// <summary>A comment line is written this often so proxies do not close an idle stream.</summary>
    public int KeepAliveSeconds { get; set; } = 15;

    /// <summary>Reconnect delay sent to the client in the SSE "retry:" field.</summary>
    public int ClientRetryMilliseconds { get; set; } = 5000;
}
