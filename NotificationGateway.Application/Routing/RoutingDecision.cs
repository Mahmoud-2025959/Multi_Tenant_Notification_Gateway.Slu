using Microsoft.EntityFrameworkCore;
using NotificationGateway.Domain.Enums;
using NotificationGateway.Domain.Providers;

namespace NotificationGateway.Application.Routing;

public sealed record RoutingDecision(
    IReadOnlyList<NotificationChannel> Channels,
    IReadOnlyList<NotificationChannel> DroppedBecauseDisabled,
    string? MatchedRule,
    IReadOnlyDictionary<NotificationChannel, TenantChannelSetting> Settings);
