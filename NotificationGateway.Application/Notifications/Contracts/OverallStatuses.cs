namespace NotificationGateway.Application.Notifications;

/// <summary>Values of <see cref="NotificationDetailDto.OverallStatus"/> (labels in Arabic/English: GET /api/meta/labels).</summary>
public static class OverallStatuses
{
    public const string Empty = "Empty";
    public const string Delivered = "Delivered";
    public const string InProgress = "InProgress";
    public const string Failed = "Failed";
    public const string PartiallyDelivered = "PartiallyDelivered";
    public const string Sent = "Sent";
}
