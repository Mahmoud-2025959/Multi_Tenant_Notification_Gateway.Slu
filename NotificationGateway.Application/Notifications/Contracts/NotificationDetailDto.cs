using System.Text.Json;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Notifications;

public sealed record NotificationDetailDto(
    Guid Id, string NotificationType, string TemplateCode, NotificationPriority Priority, string? IdempotencyKey, string? CorrelationId,
    string? RequestedBy, DateTimeOffset CreatedAt, string OverallStatus, IReadOnlyList<DeliveryDetailDto> Deliveries);
