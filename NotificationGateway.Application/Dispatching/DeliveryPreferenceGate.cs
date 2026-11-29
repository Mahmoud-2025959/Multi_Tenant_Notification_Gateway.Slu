using NotificationGateway.Application.Common;
using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Abstractions;
using NotificationGateway.Domain.Enums;
using NotificationGateway.Domain.Notifications;
using NotificationGateway.Domain.Preferences;
using NotificationGateway.Domain.Tenants;

namespace NotificationGateway.Application.Dispatching;

/// <summary>
/// Critical notifications bypass the user's preferences when both the tenant policy and the user allow it.
/// The in-app inbox is never suppressed by preferred channels or quiet hours: it is the user's record and never interrupts.
/// </summary>
public sealed class DeliveryPreferenceGate(IApplicationDbContext db) : IDeliveryPreferenceGate
{
    public async Task<ProcessResult?> ApplyAsync(NotificationDelivery delivery, Tenant tenant, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var userId = delivery.Recipient?.UserId;
        if (userId is null) return null;

        var preference = await db.UserPreferences.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (preference is null) return null;

        if (IsCriticalOverride(delivery, tenant, preference)) return null;

        if (IsOptedOut(delivery, preference))
        {
            delivery.Suppress(AppMessages.Reasons.UserOptedOut.Format(), now);
            return ProcessResult.Suppressed;
        }

        if (await IsCoveredByPreferredChannelAsync(delivery, preference, cancellationToken))
        {
            delivery.Suppress(AppMessages.Reasons.UserPrefersOtherChannels.Format(string.Join(MessageFormatting.ListSeparator, preference.PreferredChannelSet)), now);
            return ProcessResult.Suppressed;
        }

        if (delivery.Channel != NotificationChannel.InApp &&
            QuietHoursEnd(preference, preference.TimeZoneId ?? tenant.TimeZoneId, now) is { } resumeAt)
        {
            delivery.Defer(resumeAt, AppMessages.Reasons.QuietHours.Format(resumeAt), now);
            return ProcessResult.Deferred;
        }

        return null;
    }

    /// <summary>End of the user's quiet window in UTC when <paramref name="nowUtc"/> falls inside it, otherwise null.</summary>
    public static DateTimeOffset? QuietHoursEnd(NotificationUserPreference preference, string timeZoneId, DateTimeOffset nowUtc)
    {
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var timeZone)) timeZone = TimeZoneInfo.Utc;
        var local = TimeZoneInfo.ConvertTime(nowUtc, timeZone);
        var end = preference.QuietWindowEndIfInside(TimeOnly.FromDateTime(local.DateTime));
        if (end is null) return null;

        var endLocal = local.Date.Add(end.Value.ToTimeSpan());
        if (endLocal <= local.DateTime) endLocal = endLocal.AddDays(1);
        return new DateTimeOffset(endLocal, timeZone.GetUtcOffset(endLocal)).ToUniversalTime();
    }

    private static bool IsCriticalOverride(NotificationDelivery delivery, Tenant tenant, NotificationUserPreference preference) =>
        delivery.Priority == NotificationPriority.Critical && tenant.CriticalOverridesUserPreferences && preference.AllowCriticalOverride;

    private static bool IsOptedOut(NotificationDelivery delivery, NotificationUserPreference preference) =>
        preference.DisabledChannelSet.Contains(delivery.Channel) || preference.DisabledTypeSet.Contains(delivery.Notification.NotificationType);

    /// <summary>A non-preferred channel is skipped when the same notification also reaches the user on a preferred one.</summary>
    private async Task<bool> IsCoveredByPreferredChannelAsync(NotificationDelivery delivery, NotificationUserPreference preference, CancellationToken cancellationToken)
    {
        var preferred = preference.PreferredChannelSet;
        if (preferred.Count == 0 || delivery.Channel == NotificationChannel.InApp || preferred.Contains(delivery.Channel)) return false;

        var preferredList = preferred.ToList();
        return await db.Deliveries.AnyAsync(d =>
            d.NotificationId == delivery.NotificationId && d.RecipientId == delivery.RecipientId && preferredList.Contains(d.Channel), cancellationToken);
    }
}
