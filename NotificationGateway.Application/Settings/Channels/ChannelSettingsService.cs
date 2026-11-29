using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Abstractions;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Enums;
using NotificationGateway.Domain.Providers;

namespace NotificationGateway.Application.Settings;

/// <summary>Per-tenant channel activation + retry/timeout policy. A channel without a row is disabled.</summary>
public sealed class ChannelSettingsService(IApplicationDbContext db, ITenantContext tenant)
{
    private static readonly Dictionary<string, Func<ChannelSettingDto, object?>> ChannelSort = PagingExtensions.Fields<Func<ChannelSettingDto, object?>>(
        (SortFields.Channel, c => c.Channel), (SortFields.IsEnabled, c => c.IsEnabled), (SortFields.MaxAttempts, c => c.MaxAttempts));

    public async Task<IReadOnlyList<ChannelSettingDto>> ListAsync(CancellationToken ct)
    {
        tenant.RequireTenantId();
        var rows = await db.ChannelSettings.AsNoTracking().ToListAsync(ct);
        return Enum.GetValues<NotificationChannel>()
            .Select(channel => rows.FirstOrDefault(r => r.Channel == channel) is { } s
                ? ToDto(s)
                : new ChannelSettingDto(channel, false, 5, 10, 900, 15, false))
            .ToList();
    }

    /// <summary>All 7 channels (configured or not), filtered and paged in memory.</summary>
    public async Task<PagedResult<ChannelSettingDto>> ListAsync(ChannelListQuery q, CancellationToken ct)
    {
        IEnumerable<ChannelSettingDto> items = await ListAsync(ct);
        if (q.Term is { } term) items = items.Where(c => c.Channel.ToString().Has(term));
        if (q.IsEnabled is not null) items = items.Where(c => c.IsEnabled == q.IsEnabled);
        if (q.IsConfigured is not null) items = items.Where(c => c.IsConfigured == q.IsConfigured);
        return items.SortBy(q, ChannelSort, SortFields.Channel, defaultDescending: false).ToPaged(q);
    }

    public async Task<ChannelSettingDto> UpsertAsync(NotificationChannel channel, UpdateChannelSettingRequest request, CancellationToken ct)
    {
        var tenantId = tenant.RequireTenantId();
        var setting = await db.ChannelSettings.FirstOrDefaultAsync(s => s.Channel == channel, ct);
        if (setting is null)
        {
            setting = new TenantChannelSetting(tenantId, channel, request.IsEnabled);
            db.ChannelSettings.Add(setting);
        }

        setting.Update(request.IsEnabled, request.MaxAttempts, request.BaseRetryDelaySeconds, request.MaxRetryDelaySeconds, request.ProviderTimeoutSeconds);
        await db.SaveChangesAsync(ct);
        return ToDto(setting);
    }

    private static ChannelSettingDto ToDto(TenantChannelSetting s) =>
        new(s.Channel, s.IsEnabled, s.MaxAttempts, s.BaseRetryDelaySeconds, s.MaxRetryDelaySeconds, s.ProviderTimeoutSeconds, true);
}
