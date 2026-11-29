using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Abstractions;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Enums;
using NotificationGateway.Domain.Quotas;

namespace NotificationGateway.Application.Settings;

/// <summary>
/// Tenant quotas. Reading is open to the tenant admin; creating, changing, adjusting, resetting and deleting are platform
/// operator actions (enforced by the controller policy), so a tenant can never raise its own allowance.
/// </summary>
public sealed class QuotaSettingsService(IApplicationDbContext db, ITenantContext tenant, TimeProvider clock)
{
    private static readonly Dictionary<string, Func<QuotaDto, object?>> QuotaSort = PagingExtensions.Fields<Func<QuotaDto, object?>>(
        ("channel", q => q.Channel?.ToString() ?? ""), ("period", q => q.Period), ("limit", q => q.Limit),
        ("used", q => q.UsedInCurrentPeriod), ("usagePercent", q => q.UsagePercent), ("remaining", q => q.Remaining));

    /// <summary>All quotas of the current tenant with live usage (used by the summary report).</summary>
    public async Task<IReadOnlyList<QuotaDto>> ListAsync(CancellationToken ct)
    {
        tenant.RequireTenantId();
        var now = clock.GetUtcNow();
        var quotas = await db.Quotas.AsNoTracking().ToListAsync(ct);
        var usages = await db.QuotaUsages.AsNoTracking().ToListAsync(ct);
        return quotas.Select(q => ToDto(q, UsedOf(q, usages, now), now)).ToList();
    }

    public async Task<PagedResult<QuotaDto>> ListAsync(QuotaListQuery q, CancellationToken ct)
    {
        IEnumerable<QuotaDto> items = await ListAsync(ct);
        if (q.Channel is not null) items = items.Where(x => x.Channel == q.Channel);
        if (q.Period is not null) items = items.Where(x => x.Period == q.Period);
        if (q.MinUsagePercent is not null) items = items.Where(x => x.UsagePercent >= q.MinUsagePercent);
        if (q.Term is { } term) items = items.Where(x => (x.Channel?.ToString() ?? "all").Has(term));
        return items.SortBy(q, QuotaSort, "channel", defaultDescending: false).ToPaged(q);
    }

    public async Task<QuotaDto> GetAsync(Guid id, CancellationToken ct)
    {
        tenant.RequireTenantId();
        var quota = await db.Quotas.AsNoTracking().FirstOrDefaultAsync(q => q.Id == id, ct) ?? throw new NotFoundException("Quota", id);
        return await ToDtoAsync(quota, ct);
    }

    public async Task<QuotaDto> UpsertAsync(UpsertQuotaRequest request, CancellationToken ct)
    {
        var tenantId = tenant.RequireTenantId();
        var quota = await db.Quotas.FirstOrDefaultAsync(q => q.Channel == request.Channel && q.Period == request.Period, ct);
        if (quota is null)
        {
            quota = new NotificationQuota(tenantId, request.Channel, request.Period, request.Limit);
            db.Quotas.Add(quota);
        }
        else
        {
            quota.UpdateLimit(request.Limit);
        }
        await db.SaveChangesAsync(ct);
        return await ToDtoAsync(quota, ct);
    }

    /// <summary>Set a new limit, or raise/lower the current one by a delta. Takes effect on the very next send.</summary>
    public async Task<QuotaDto> AdjustAsync(Guid id, AdjustQuotaRequest request, CancellationToken ct)
    {
        tenant.RequireTenantId();
        if ((request.Limit is null) == (request.AdjustBy is null))
            throw RequestValidationException.For("Limit", "Give exactly one of Limit or AdjustBy.");
        if (request.AdjustBy == 0)
            throw RequestValidationException.For("AdjustBy", "AdjustBy cannot be 0.");

        var quota = await db.Quotas.FirstOrDefaultAsync(q => q.Id == id, ct) ?? throw new NotFoundException("Quota", id);
        if (request.Limit is not null) quota.UpdateLimit(request.Limit.Value);
        else quota.AdjustLimit(request.AdjustBy!.Value);
        await db.SaveChangesAsync(ct);
        return await ToDtoAsync(quota, ct);
    }

    /// <summary>Starts the CURRENT period again from zero (e.g. the tenant bought extra volume). Past periods are untouched.</summary>
    public async Task<QuotaDto> ResetUsageAsync(Guid id, CancellationToken ct)
    {
        tenant.RequireTenantId();
        var quota = await db.Quotas.FirstOrDefaultAsync(q => q.Id == id, ct) ?? throw new NotFoundException("Quota", id);
        var now = clock.GetUtcNow();
        var channelKey = ChannelKey(quota.Channel);
        var periodKey = NotificationQuota.PeriodKey(quota.Period, now);
        var usage = await db.QuotaUsages.FirstOrDefaultAsync(u => u.ChannelKey == channelKey && u.PeriodKey == periodKey, ct);
        if (usage is not null)
        {
            usage.Reset();
            await db.SaveChangesAsync(ct);
        }
        return ToDto(quota, 0, now);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        var quota = await db.Quotas.FirstOrDefaultAsync(q => q.Id == id, ct) ?? throw new NotFoundException("Quota", id);
        db.Quotas.Remove(quota);
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Platform view: every tenant's quotas and how close each is to its limit. SystemAdmin only.</summary>
    public async Task<PagedResult<TenantQuotaDto>> ListAllTenantsAsync(AdminQuotaListQuery q, CancellationToken ct)
    {
        if (!tenant.IsSystemAdmin) throw new TenantAccessDeniedException("System administrators only.");
        using var systemScope = tenant.BeginSystemScope();
        var now = clock.GetUtcNow();

        var quotaQuery = db.Quotas.AsNoTracking();
        if (q.TenantId is not null) quotaQuery = quotaQuery.Where(x => x.TenantId == q.TenantId);
        if (q.Channel is not null) quotaQuery = quotaQuery.Where(x => x.Channel == q.Channel);
        if (q.Period is not null) quotaQuery = quotaQuery.Where(x => x.Period == q.Period);
        var quotas = await quotaQuery.ToListAsync(ct);

        var tenantIds = quotas.Select(x => x.TenantId).Distinct().ToList();
        var tenants = await db.Tenants.AsNoTracking().Where(t => tenantIds.Contains(t.Id)).ToDictionaryAsync(t => t.Id, ct);
        var periodKeys = new[] { NotificationQuota.PeriodKey(QuotaPeriod.Daily, now), NotificationQuota.PeriodKey(QuotaPeriod.Monthly, now) };
        var usages = await db.QuotaUsages.AsNoTracking()
            .Where(u => tenantIds.Contains(u.TenantId) && periodKeys.Contains(u.PeriodKey)).ToListAsync(ct);

        IEnumerable<TenantQuotaDto> rows = quotas
            .Where(x => tenants.ContainsKey(x.TenantId))
            .Select(x => new TenantQuotaDto(x.TenantId, tenants[x.TenantId].Code, tenants[x.TenantId].Name,
                ToDto(x, UsedOf(x, usages.Where(u => u.TenantId == x.TenantId), now), now)));

        if (q.Term is { } term) rows = rows.Where(r => r.TenantCode.Has(term) || r.TenantName.Has(term));
        if (q.MinUsagePercent is not null) rows = rows.Where(r => r.Quota.UsagePercent >= q.MinUsagePercent);
        if (q.ExceededOnly == true) rows = rows.Where(r => r.Quota.IsExceeded || r.Quota.Remaining == 0);

        var sort = PagingExtensions.Fields<Func<TenantQuotaDto, object?>>(
            ("tenantCode", r => r.TenantCode), ("usagePercent", r => r.Quota.UsagePercent), ("remaining", r => r.Quota.Remaining),
            ("limit", r => r.Quota.Limit), ("used", r => r.Quota.UsedInCurrentPeriod));
        return rows.SortBy(q, sort, "usagePercent", defaultDescending: true).ToPaged(q);
    }

    private async Task<QuotaDto> ToDtoAsync(NotificationQuota quota, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var channelKey = ChannelKey(quota.Channel);
        var periodKey = NotificationQuota.PeriodKey(quota.Period, now);
        var used = await db.QuotaUsages.AsNoTracking()
            .Where(u => u.ChannelKey == channelKey && u.PeriodKey == periodKey).Select(u => (long?)u.Used).FirstOrDefaultAsync(ct) ?? 0;
        return ToDto(quota, used, now);
    }

    private static long UsedOf(NotificationQuota q, IEnumerable<QuotaUsage> usages, DateTimeOffset now)
    {
        var periodKey = NotificationQuota.PeriodKey(q.Period, now);
        var channelKey = ChannelKey(q.Channel);
        return usages.FirstOrDefault(u => u.ChannelKey == channelKey && u.PeriodKey == periodKey)?.Used ?? 0;
    }

    private static string ChannelKey(NotificationChannel? channel) => channel?.ToString() ?? "*";

    private static QuotaDto ToDto(NotificationQuota q, long used, DateTimeOffset now)
    {
        var percent = q.Limit == 0 ? (used > 0 ? 100 : 0) : Math.Round(100.0 * used / q.Limit, 1);
        return new QuotaDto(q.Id, q.Channel, q.Period, q.Limit, used, Math.Max(0, q.Limit - used), percent, used > q.Limit,
            NotificationQuota.PeriodKey(q.Period, now), NotificationQuota.PeriodEnd(q.Period, now));
    }
}
