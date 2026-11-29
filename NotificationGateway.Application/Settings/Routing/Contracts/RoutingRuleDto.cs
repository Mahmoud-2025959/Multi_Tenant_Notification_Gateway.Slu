using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Settings;

public sealed record RoutingRuleDto(
    Guid Id, string Name, string? NotificationType, NotificationPriority? MinPriority, IReadOnlyList<NotificationChannel> Channels,
    int Order, bool AllowCallerOverride, bool IsActive);
