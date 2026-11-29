using NotificationGateway.Domain.Common;
using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Settings;

public sealed record CreateTenantRequest(string Code, string Name, TemplateLanguage DefaultLanguage = TemplateLanguage.Ar, string TimeZoneId = DomainDefaults.TimeZoneId);
