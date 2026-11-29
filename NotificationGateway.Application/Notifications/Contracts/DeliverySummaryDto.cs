using System.Text.Json;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Notifications;

public sealed record DeliverySummaryDto(Guid DeliveryId, string? RecipientUserId, NotificationChannel Channel, DeliveryStatus Status, DateTimeOffset? NextAttemptAt);
