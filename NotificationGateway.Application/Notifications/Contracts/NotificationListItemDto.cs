using System.Text.Json;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Notifications;

public sealed record NotificationListItemDto(
    Guid Id, string NotificationType, string TemplateCode, NotificationPriority Priority, DateTimeOffset CreatedAt,
    int DeliveryCount, int DeliveredOrSent, int Failed, int Pending);
