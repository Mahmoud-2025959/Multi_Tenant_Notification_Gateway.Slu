using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Settings;

public sealed record UserPreferenceDto(
    string UserId, TemplateLanguage? Language, IReadOnlyCollection<NotificationChannel> PreferredChannels, IReadOnlyCollection<NotificationChannel> DisabledChannels,
    IReadOnlyCollection<string> DisabledNotificationTypes, TimeOnly? QuietHoursStart, TimeOnly? QuietHoursEnd,
    string? TimeZoneId, bool AllowCriticalOverride);
