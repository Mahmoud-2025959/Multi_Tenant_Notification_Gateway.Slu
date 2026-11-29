namespace NotificationGateway.Application.Common;

/// <summary>Formatting shared by messages and responses.</summary>
public static class MessageFormatting
{
    /// <summary>Separator of a list inside a message ("Email, Sms").</summary>
    public const string ListSeparator = ", ";

    /// <summary>Shown instead of a personal address too short to mask partially.</summary>
    public const string FullMask = "****";

    /// <summary>Shown when a tenant id has no known code.</summary>
    public const string UnknownValue = "?";

    /// <summary>Placeholder stored before the real encrypted value is known (the id is part of the encryption binding).</summary>
    public const string PendingSecret = "pending";
}
