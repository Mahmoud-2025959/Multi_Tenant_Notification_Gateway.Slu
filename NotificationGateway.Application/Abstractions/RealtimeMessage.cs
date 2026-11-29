namespace NotificationGateway.Application.Abstractions;

public sealed record RealtimeMessage(
    Guid DeliveryId,
    Guid NotificationId,
    string NotificationType,
    string Priority,
    string? Title,
    string Body,
    DateTimeOffset SentAt);
