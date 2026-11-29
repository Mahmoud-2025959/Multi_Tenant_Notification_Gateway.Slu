using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;

namespace NotificationGateway.Application.Settings;

public sealed record UpdateChannelSettingRequest(
    bool IsEnabled, int MaxAttempts = 5, int BaseRetryDelaySeconds = 10, int MaxRetryDelaySeconds = 900, int ProviderTimeoutSeconds = 15);
