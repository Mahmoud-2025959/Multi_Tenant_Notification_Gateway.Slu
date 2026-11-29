using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Settings;

/// <summary>Routing rules filters. Search: rule name, notification type. Sort: order (default), name.</summary>
public sealed class RoutingRuleListQuery : PageQuery
{
    public bool? IsActive { get; set; }
    public string? NotificationType { get; set; }
    public NotificationPriority? MinPriority { get; set; }
}
