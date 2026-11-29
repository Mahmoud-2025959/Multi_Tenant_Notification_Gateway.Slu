using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Abstractions;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Enums;
using NotificationGateway.Domain.Templates;

namespace NotificationGateway.Application.Templates;

/// <summary>
/// Resolution order: tenant template (requested language) → tenant template (tenant default language)
/// → shared template (requested language) → shared template (tenant default language). Latest active version wins.
/// </summary>
public sealed class TemplateResolver(IApplicationDbContext db)
{
    public async Task<NotificationTemplate?> ResolveAsync(Guid tenantId, string code, NotificationChannel channel,
        TemplateLanguage requested, TemplateLanguage tenantDefault, CancellationToken ct)
    {
        var normalized = code.Trim().ToUpperInvariant();
        var candidates = await db.Templates.AsNoTracking()
            .Where(t => t.Code == normalized && t.Channel == channel && t.IsActive)
            .ToListAsync(ct);

        NotificationTemplate? Pick(Guid? owner, TemplateLanguage language) => candidates
            .Where(t => t.TenantId == owner && t.Language == language)
            .OrderByDescending(t => t.Version)
            .FirstOrDefault();

        return Pick(tenantId, requested) ?? Pick(tenantId, tenantDefault) ?? Pick(null, requested) ?? Pick(null, tenantDefault);
    }
}
