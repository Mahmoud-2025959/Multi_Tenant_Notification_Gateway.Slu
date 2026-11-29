namespace NotificationGateway.Infrastructure;

/// <summary>Configuration keys read by the infrastructure layer (options classes carry their own SectionName).</summary>
public static class ConfigurationKeys
{
    /// <summary>Name under ConnectionStrings.</summary>
    public const string ConnectionStringName = "NotificationGateway";

    public const string CircuitBreakerSection = "CircuitBreaker";

    /// <summary>Environment variable with the connection string used by <c>dotnet ef</c> at design time.</summary>
    public const string DesignConnectionVariable = "NG_DESIGN_CONNECTION";

    public const string DefaultDesignConnection =
        "Server=(localdb)\\MSSQLLocalDB;Database=NotificationGateway;Trusted_Connection=True;TrustServerCertificate=True";
}
