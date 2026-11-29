using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Abstractions;
using NotificationGateway.Application.Common;

namespace NotificationGateway.Application.Settings;

/// <summary>
/// Resolves a client-supplied tenant reference ("tenant-001" code or GUID) to a tenant id.
/// The result is only ever COMPARED with the authenticated tenant; it never replaces it (spec §6:
/// "Never trust a client-supplied tenantId without validating it against the authenticated user's tenant").
/// </summary>
public sealed class TenantDirectory(IApplicationDbContext db)
{
    public async Task<Guid?> ResolveAsync(string? reference, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(reference)) return null;
        if (Guid.TryParse(reference, out var id))
            return await db.Tenants.AsNoTracking().Where(t => t.Id == id).Select(t => (Guid?)t.Id).FirstOrDefaultAsync(ct);

        var code = reference.Trim().ToLowerInvariant();
        return await db.Tenants.AsNoTracking().Where(t => t.Code == code).Select(t => (Guid?)t.Id).FirstOrDefaultAsync(ct);
    }

    /// <summary>Throws 403 when the reference does not point at the caller's own tenant.</summary>
    public async Task EnsureIsCurrentAsync(string? reference, ITenantContext tenant, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(reference)) return;
        var resolved = await ResolveAsync(reference, ct);
        if (resolved is null || resolved != tenant.TenantId)
            throw new TenantAccessDeniedException("The tenantId in the request does not match the authenticated tenant.");
    }
}
