using System.Text.Json;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Notifications;

public sealed record DeliveryDetailDto(
    Guid DeliveryId, Guid RecipientId, string? RecipientUserId, NotificationChannel Channel, DeliveryStatus Status, int AttemptCount,
    int MaxAttempts, string? LastProviderKey, string? ProviderMessageId, string? LastError, string? Address, string? Subject,
    TemplateLanguage? Language, int? TemplateVersion, DateTimeOffset CreatedAt, DateTimeOffset? SentAt, DateTimeOffset? DeliveredAt,
    DateTimeOffset? NextAttemptAt, IReadOnlyList<DeliveryAttemptDto> Attempts);
