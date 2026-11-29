namespace NotificationGateway.Domain.Common;

/// <summary>Fixed values the domain model relies on, named once.</summary>
public static class DomainDefaults
{
    /// <summary>Stored value of an empty JSON settings/data document.</summary>
    public const string EmptyJsonObject = "{}";

    /// <summary>Time zone of a tenant created without one.</summary>
    public const string TimeZoneId = "Africa/Cairo";

    /// <summary>Prefix of the idempotency key sent to providers (followed by the delivery id).</summary>
    public const string ProviderIdempotencyKeyPrefix = "ng-";

    /// <summary>Quota counter period keys.</summary>
    public const string DailyPeriodKeyFormat = "yyyy-MM-dd";
    public const string MonthlyPeriodKeyFormat = "yyyy-MM";
}
