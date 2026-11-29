using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Abstractions;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Settings;

public sealed class TenantNotificationSettingsService(
    IApplicationDbContext db,
    ITenantContext tenant,
    ChannelSettingsService channels,
    ProviderConfigurationService providers,
    QuotaSettingsService quotas)
{
    public async Task<NotificationSettingsDto> GetAsync(CancellationToken ct)
    {
        var tenantId = tenant.RequireTenantId();
        var t = await db.Tenants.AsNoTracking().FirstAsync(x => x.Id == tenantId, ct);

        var result = new List<ChannelWithChainDto>();
        foreach (var setting in await channels.ListAsync(ct))
            result.Add(new ChannelWithChainDto(setting, setting.IsConfigured ? await providers.GetChainAsync(setting.Channel, ct) : Array.Empty<ProviderChainItemDto>()));

        return new NotificationSettingsDto(
            new TenantPolicyDto(t.Id, t.Code, t.Name, t.DefaultLanguage, t.TimeZoneId, t.CriticalOverridesUserPreferences, t.QuotaExceededPolicy, t.RequestsPerMinute),
            result,
            await quotas.ListAsync(ct));
    }

    public async Task<NotificationSettingsDto> UpdateAsync(UpdateNotificationSettingsRequest request, CancellationToken ct)
    {
        Guard.TimeZone(request.TimeZoneId, nameof(request.TimeZoneId));
        var tenantId = tenant.RequireTenantId();
        var t = await db.Tenants.FirstAsync(x => x.Id == tenantId, ct);
        t.UpdatePolicies(request.CriticalOverridesUserPreferences, t.QuotaExceededPolicy, t.RequestsPerMinute, request.DefaultLanguage, request.TimeZoneId);
        await db.SaveChangesAsync(ct);
        return await GetAsync(ct);
    }
}
