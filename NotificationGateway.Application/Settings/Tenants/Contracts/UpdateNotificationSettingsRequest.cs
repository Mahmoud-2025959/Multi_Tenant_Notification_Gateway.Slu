using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Settings;

/// <summary>What a TENANT admin may change. Rate limit and quota policy are commercial limits set by the platform.</summary>
public sealed record UpdateNotificationSettingsRequest(bool CriticalOverridesUserPreferences, TemplateLanguage DefaultLanguage, string TimeZoneId);
