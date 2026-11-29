using System.Text.Json;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Notifications;

/// <summary>
/// GET /api/notifications filters. Search: notification type, template code, correlation id, idempotency key,
/// requested-by, recipient user id. Sort: createdAt (default, desc), priority, notificationType, templateCode.
/// </summary>
public sealed class NotificationQuery : NotificationGateway.Application.Common.PageQuery
{
    public string? NotificationType { get; set; }
    public string? TemplateCode { get; set; }
    public DeliveryStatus? Status { get; set; }
    public NotificationChannel? Channel { get; set; }
    public DateTimeOffset? From { get; set; }
    public DateTimeOffset? To { get; set; }
    public string? ProviderKey { get; set; }
    public NotificationPriority? Priority { get; set; }
    public string? RecipientUserId { get; set; }
    public string? CorrelationId { get; set; }
}
