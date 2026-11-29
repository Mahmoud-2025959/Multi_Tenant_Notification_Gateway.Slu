namespace NotificationGateway.Application.Common;

/// <summary>Names of the structured-log scope properties (Serilog/Seq filter on them).</summary>
public static class LogProperties
{
    public const string TenantId = "TenantId";
    public const string DeliveryId = "DeliveryId";
}
