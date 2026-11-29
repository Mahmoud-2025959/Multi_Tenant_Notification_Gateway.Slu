using System.Text.Json;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Notifications;

/// <summary>
/// Dead-letter / problem deliveries filters. Default statuses: DeadLettered, Uncertain, Failed.
/// Search: recipient user id, provider key, provider message id, last error. Sort: updatedAt (default, desc), createdAt, attemptCount.
/// </summary>
public sealed class ProblemDeliveryQuery : NotificationGateway.Application.Common.PageQuery
{
    public DeliveryStatus? Status { get; set; }
    public NotificationChannel? Channel { get; set; }
    public string? ProviderKey { get; set; }
    public DateTimeOffset? From { get; set; }
    public DateTimeOffset? To { get; set; }
}
