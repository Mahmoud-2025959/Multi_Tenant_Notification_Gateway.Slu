using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Abstractions;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Enums;
using NotificationGateway.Domain.Routing;

namespace NotificationGateway.Application.Settings;

public sealed class RoutingRuleService(IApplicationDbContext db, ITenantContext tenant)
{
    private static readonly Dictionary<string, Func<IQueryable<NotificationRoutingRule>, bool, IQueryable<NotificationRoutingRule>>> RuleSort = PagingExtensions.Fields(
        (SortFields.Order, PagingExtensions.By<NotificationRoutingRule, int>(r => r.Order)),
        (SortFields.Name, PagingExtensions.By<NotificationRoutingRule, string>(r => r.Name)));

    public async Task<PagedResult<RoutingRuleDto>> ListAsync(RoutingRuleListQuery q, CancellationToken ct)
    {
        tenant.RequireTenantId();
        var query = db.RoutingRules.AsNoTracking();
        if (q.IsActive is not null) query = query.Where(r => r.IsActive == q.IsActive);
        if (!string.IsNullOrWhiteSpace(q.NotificationType)) query = query.Where(r => r.NotificationType == q.NotificationType);
        if (q.MinPriority is not null) query = query.Where(r => r.MinPriority == q.MinPriority);
        if (q.Term is { } term) query = query.Where(r => r.Name.Contains(term) || (r.NotificationType != null && r.NotificationType.Contains(term)));
        return (await query.SortBy(q, RuleSort, SortFields.Order, defaultDescending: false).ToPagedAsync(q, ct)).Map(ToDto);
    }

    public async Task<RoutingRuleDto> CreateAsync(UpsertRoutingRuleRequest request, CancellationToken ct)
    {
        Guard.Required(request.Name, nameof(request.Name));
        var rule = new NotificationRoutingRule(tenant.RequireTenantId(), request.Name.Trim(), request.NotificationType, request.MinPriority,
            request.Channels ?? Array.Empty<NotificationChannel>(), request.Order, request.AllowCallerOverride);
        if (!request.IsActive)
            rule.Update(rule.Name, rule.NotificationType, rule.MinPriority, rule.ChannelList, rule.Order, rule.AllowCallerOverride, false);
        db.RoutingRules.Add(rule);
        await db.SaveChangesAsync(ct);
        return ToDto(rule);
    }

    public async Task<RoutingRuleDto> UpdateAsync(Guid id, UpsertRoutingRuleRequest request, CancellationToken ct)
    {
        Guard.Required(request.Name, nameof(request.Name));
        var rule = await db.RoutingRules.FirstOrDefaultAsync(r => r.Id == id, ct) ?? throw new NotFoundException(ResourceType.RoutingRule, id);
        rule.Update(request.Name.Trim(), request.NotificationType, request.MinPriority, request.Channels ?? Array.Empty<NotificationChannel>(),
            request.Order, request.AllowCallerOverride, request.IsActive);
        await db.SaveChangesAsync(ct);
        return ToDto(rule);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        var rule = await db.RoutingRules.FirstOrDefaultAsync(r => r.Id == id, ct) ?? throw new NotFoundException(ResourceType.RoutingRule, id);
        db.RoutingRules.Remove(rule);
        await db.SaveChangesAsync(ct);
    }

    private static RoutingRuleDto ToDto(NotificationRoutingRule r) =>
        new(r.Id, r.Name, r.NotificationType, r.MinPriority, r.ChannelList, r.Order, r.AllowCallerOverride, r.IsActive);
}
