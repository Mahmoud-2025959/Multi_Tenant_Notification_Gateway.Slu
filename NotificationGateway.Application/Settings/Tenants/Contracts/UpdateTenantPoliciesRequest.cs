using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Settings;

public sealed record UpdateTenantPoliciesRequest(
    bool CriticalOverridesUserPreferences, QuotaExceededPolicy QuotaExceededPolicy, int RequestsPerMinute,
    TemplateLanguage DefaultLanguage, string TimeZoneId);
