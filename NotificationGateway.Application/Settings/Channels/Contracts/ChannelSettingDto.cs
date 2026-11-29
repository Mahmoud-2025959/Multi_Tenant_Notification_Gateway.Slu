using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Settings;

public sealed record ChannelSettingDto(
    NotificationChannel Channel, bool IsEnabled, int MaxAttempts, int BaseRetryDelaySeconds, int MaxRetryDelaySeconds,
    int ProviderTimeoutSeconds, bool IsConfigured);
