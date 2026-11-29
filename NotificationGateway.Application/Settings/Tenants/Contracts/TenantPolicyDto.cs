using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Settings;

public sealed record TenantPolicyDto(
    Guid TenantId, string Code, string Name, TemplateLanguage DefaultLanguage, string TimeZoneId,
    bool CriticalOverridesUserPreferences, QuotaExceededPolicy QuotaExceededPolicy, int RequestsPerMinute);
