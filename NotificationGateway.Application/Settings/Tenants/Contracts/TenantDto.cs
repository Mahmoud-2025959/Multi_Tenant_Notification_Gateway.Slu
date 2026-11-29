using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Settings;

public sealed record TenantDto(
    Guid Id, string Code, string Name, bool IsActive, TemplateLanguage DefaultLanguage, string TimeZoneId,
    bool CriticalOverridesUserPreferences, QuotaExceededPolicy QuotaExceededPolicy, int RequestsPerMinute, DateTimeOffset CreatedAt);
