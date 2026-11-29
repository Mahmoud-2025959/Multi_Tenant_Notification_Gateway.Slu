using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Abstractions;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Enums;
using NotificationGateway.Domain.Tenants;

namespace NotificationGateway.Application.Settings;

/// <summary>Platform operator only (enforced by the "SystemAdmin" policy). Onboarding a tenant is data only.</summary>
public sealed class TenantAdminService(IApplicationDbContext db)
{
    private static readonly Dictionary<string, Func<IQueryable<Tenant>, bool, IQueryable<Tenant>>> TenantSort = PagingExtensions.Fields(
        (SortFields.Code, PagingExtensions.By<Tenant, string>(t => t.Code)),
        (SortFields.Name, PagingExtensions.By<Tenant, string>(t => t.Name)),
        (SortFields.CreatedAt, PagingExtensions.By<Tenant, DateTimeOffset>(t => t.CreatedAt)),
        (SortFields.IsActive, PagingExtensions.By<Tenant, bool>(t => t.IsActive)));

    public async Task<PagedResult<TenantDto>> ListAsync(TenantListQuery q, CancellationToken ct)
    {
        var query = db.Tenants.AsNoTracking();
        if (q.Term is { } term) query = query.Where(t => t.Code.Contains(term) || t.Name.Contains(term));
        if (q.IsActive is not null) query = query.Where(t => t.IsActive == q.IsActive);
        if (q.DefaultLanguage is not null) query = query.Where(t => t.DefaultLanguage == q.DefaultLanguage);
        return (await query.SortBy(q, TenantSort, SortFields.Code, defaultDescending: false).ToPagedAsync(q, ct)).Map(ToDto);
    }

    public async Task<TenantDto> GetAsync(Guid id, CancellationToken ct) =>
        ToDto(await db.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, ct) ?? throw new NotFoundException(ResourceType.Tenant, id));

    public async Task<TenantDto> CreateAsync(CreateTenantRequest request, CancellationToken ct)
    {
        Guard.Required(request.Code, nameof(request.Code));
        Guard.Required(request.Name, nameof(request.Name));
        Guard.MaxLength(request.Code, 64, nameof(request.Code));
        Guard.MaxLength(request.Name, 200, nameof(request.Name));
        Guard.TimeZone(request.TimeZoneId, nameof(request.TimeZoneId));

        var code = request.Code.Trim().ToLowerInvariant();
        if (await db.Tenants.AnyAsync(t => t.Code == code, ct))
            throw new ConflictException(AppMessages.Tenants.CodeTaken, code);

        var tenant = new Tenant(code, request.Name.Trim(), request.DefaultLanguage, request.TimeZoneId);
        db.Tenants.Add(tenant);
        await db.SaveChangesAsync(ct);
        return ToDto(tenant);
    }

    public async Task<TenantDto> UpdatePoliciesAsync(Guid id, UpdateTenantPoliciesRequest request, CancellationToken ct)
    {
        Guard.TimeZone(request.TimeZoneId, nameof(request.TimeZoneId));
        var tenant = await db.Tenants.FirstOrDefaultAsync(t => t.Id == id, ct) ?? throw new NotFoundException(ResourceType.Tenant, id);
        tenant.UpdatePolicies(request.CriticalOverridesUserPreferences, request.QuotaExceededPolicy, request.RequestsPerMinute,
            request.DefaultLanguage, request.TimeZoneId);
        await db.SaveChangesAsync(ct);
        return ToDto(tenant);
    }

    public async Task SetActiveAsync(Guid id, bool active, CancellationToken ct)
    {
        var tenant = await db.Tenants.FirstOrDefaultAsync(t => t.Id == id, ct) ?? throw new NotFoundException(ResourceType.Tenant, id);
        if (active) tenant.Activate(); else tenant.Deactivate();
        await db.SaveChangesAsync(ct);
    }

    internal static TenantDto ToDto(Tenant t) => new(t.Id, t.Code, t.Name, t.IsActive, t.DefaultLanguage, t.TimeZoneId,
        t.CriticalOverridesUserPreferences, t.QuotaExceededPolicy, t.RequestsPerMinute, t.CreatedAt);
}
