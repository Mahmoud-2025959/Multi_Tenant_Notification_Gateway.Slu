using System.Text.Json;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Notifications;

public sealed record SendNotificationRequest(
    string NotificationType,
    string TemplateCode,
    NotificationPriority Priority,
    JsonElement? Data,
    IReadOnlyList<RecipientRequest>? Recipients,   // nullable: the spec shape sends a single "recipient" instead
    IReadOnlyList<NotificationChannel>? Channels,
    string? IdempotencyKey,
    string? CorrelationId,
    string? TenantId = null,    // optional; when present it must match the authenticated tenant (never trusted on its own)
    RecipientRequest? Recipient = null);   // spec §5.A shape: a single "recipient" (merged into Recipients)
