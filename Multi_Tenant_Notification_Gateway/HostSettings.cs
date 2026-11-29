namespace Multi_Tenant_Notification_Gateway;

/// <summary>Configuration keys, paths and Swagger values used while building the host.</summary>
public static class HostSettings
{
    public const string KnownProxiesKey = "ForwardedHeaders:KnownProxies";
    public const string MigrateOnStartupKey = "Database:MigrateOnStartup";
    public const string SeedDemoDataKey = "Database:SeedDemoData";
    public const string HealthPath = "/health";

    public const string ApiVersion = "v1";
    public const string ApiTitle = "Multi-Tenant Notification Gateway";
    public const string BearerScheme = "bearer";
    public const string BearerFormat = "JWT";
    public const string BearerDescription = "JWT from the Attendance System (or POST /api/dev/token in Development).";

    /// <summary>Swagger schema ids: nested types "Outer+Inner" become "Outer.Inner".</summary>
    public const string NestedTypeSeparator = "+";
    public const string SchemaIdSeparator = ".";
}
