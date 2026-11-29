using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Settings;

public sealed record UpdateUserPreferenceRequest(
    TemplateLanguage? Language, IReadOnlyList<NotificationChannel>? DisabledChannels, IReadOnlyList<string>? DisabledNotificationTypes,
    TimeOnly? QuietHoursStart, TimeOnly? QuietHoursEnd, string? TimeZoneId, bool AllowCriticalOverride = true,
    IReadOnlyList<NotificationChannel>? PreferredChannels = null);
