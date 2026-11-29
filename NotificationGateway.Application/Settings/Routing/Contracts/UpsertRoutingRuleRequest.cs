using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Settings;

public sealed record UpsertRoutingRuleRequest(
    string Name, string? NotificationType, NotificationPriority? MinPriority, IReadOnlyList<NotificationChannel> Channels,
    int Order, bool AllowCallerOverride = true, bool IsActive = true);
