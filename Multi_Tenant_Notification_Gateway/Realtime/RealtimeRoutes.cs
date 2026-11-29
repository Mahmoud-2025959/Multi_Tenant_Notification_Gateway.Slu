namespace Multi_Tenant_Notification_Gateway.Realtime;

/// <summary>Paths of the real-time endpoints (the only paths where a token in the query string is accepted).</summary>
public static class RealtimeRoutes
{
    public const string HubsPrefix = "/hubs";
    public const string NotificationsHub = HubsPrefix + "/notifications";
    public const string Stream = "/" + StreamRoute;
    public const string StreamRoute = "api/me/notifications/stream";

    /// <summary>SignalR client method / SSE event carrying one notification.</summary>
    public const string NotificationEvent = "notification";
}
