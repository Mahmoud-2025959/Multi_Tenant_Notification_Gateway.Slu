using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Abstractions;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Enums;
using NotificationGateway.Domain.Preferences;

namespace NotificationGateway.Application.Settings;

/// <summary>The calling user's own preferences inside the calling tenant.</summary>
public sealed class UserPreferenceService(IApplicationDbContext db, ITenantContext tenant, TimeProvider clock)
{
    public async Task<UserPreferenceDto> GetMineAsync(CancellationToken ct)
    {
        var (tenantId, userId) = Caller();
        var pref = await db.UserPreferences.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == userId, ct)
                   ?? new NotificationUserPreference(tenantId, userId);
        return ToDto(pref);
    }

    public async Task<UserPreferenceDto> UpdateMineAsync(UpdateUserPreferenceRequest request, CancellationToken ct)
    {
        Guard.TimeZone(request.TimeZoneId, nameof(request.TimeZoneId));
        var (tenantId, userId) = Caller();
        var pref = await db.UserPreferences.FirstOrDefaultAsync(p => p.UserId == userId, ct);
        if (pref is null)
        {
            pref = new NotificationUserPreference(tenantId, userId);
            db.UserPreferences.Add(pref);
        }

        pref.Update(request.Language, request.DisabledChannels ?? Array.Empty<NotificationChannel>(),
            request.DisabledNotificationTypes ?? Array.Empty<string>(), request.QuietHoursStart, request.QuietHoursEnd,
            request.TimeZoneId, request.AllowCriticalOverride, clock.GetUtcNow(), request.PreferredChannels);
        await db.SaveChangesAsync(ct);
        return ToDto(pref);
    }

    private (Guid TenantId, string UserId) Caller()
    {
        var tenantId = tenant.RequireTenantId();
        var userId = tenant.UserId ?? throw new TenantAccessDeniedException("The token has no user id (sub).");
        return (tenantId, userId);
    }

    private static UserPreferenceDto ToDto(NotificationUserPreference p) => new(p.UserId, p.Language, p.PreferredChannelSet.ToList(), p.DisabledChannelSet.ToList(),
        p.DisabledTypeSet.ToList(), p.QuietHoursStart, p.QuietHoursEnd, p.TimeZoneId, p.AllowCriticalOverride);
}
