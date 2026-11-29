namespace NotificationGateway.Application.Common;

/// <summary>Field names used in validation errors that are not a single request property.</summary>
public static class ValidationFields
{
    public const string ProviderKey = "ProviderKey";
    public const string Settings = "Settings";
    public const string Configuration = "Configuration";
    public const string Channels = "Channels";
    public const string Data = "Data";
    public const string IdempotencyKey = "IdempotencyKey";
    public const string From = "from";
}
