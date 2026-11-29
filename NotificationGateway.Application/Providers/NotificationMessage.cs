using System.Text.Json;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Providers;

public sealed record NotificationMessage(
    Guid TenantId,
    Guid NotificationId,
    Guid DeliveryId,
    string IdempotencyKey,
    NotificationChannel Channel,
    string NotificationType,
    NotificationPriority Priority,
    string? RecipientUserId,
    string? Address,
    string? Subject,
    string Body,
    ProviderConfigurationContext Configuration);
