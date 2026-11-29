using System.Text.Json;

namespace NotificationGateway.Application.Notifications;

public sealed record SendNotificationResponse(
    Guid NotificationId,
    bool Replayed,
    IReadOnlyList<DeliverySummaryDto> Deliveries,
    IReadOnlyList<string> Warnings);
