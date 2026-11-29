using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Abstractions;
using NotificationGateway.Application.Common;
using NotificationGateway.Application.Routing;
using NotificationGateway.Application.Templates;
using NotificationGateway.Domain.Enums;
using NotificationGateway.Domain.Notifications;
using NotificationGateway.Domain.Outbox;
using NotificationGateway.Domain.Quotas;

namespace NotificationGateway.Application.Notifications;
/// <summary>
/// NotificationOrchestrator: the accept path (POST /api/notifications/send) plus cancel / requeue commands.
/// Everything in SendAsync happens in ONE transaction: idempotency check, routing (ChannelRouter), template rendering
/// (TemplateResolver + TemplateRenderer, content is snapshotted), quota consumption, notification + deliveries, outbox row.
/// Providers are never called here: the API returns 202 and the NotificationDispatcher (DeliveryProcessor) delivers
/// asynchronously, so a slow SMS vendor can never slow down the calling module.
/// </summary>
public sealed class NotificationOrchestrator(
    IApplicationDbContext db,
    ITenantContext tenant,
    ChannelRouter router,
    TemplateResolver templates,
    IQuotaCounter quotaCounter,
    IUnitOfWork unitOfWork,
    IDispatchSignal dispatchSignal,
    IMessageLocalizer messages,
    TimeProvider clock)
{
    public const int MaxRecipientsPerRequest = 1000;

    /// <summary>Maximum length of the notification type and of the idempotency key.</summary>
    public const int MaxKeyLength = 128;
    public const string OutboxTypeDeliveriesQueued = "deliveries.queued";

    private static readonly JsonSerializerOptions HashJson = new() { WriteIndented = false };

    public async Task<SendNotificationResponse> SendAsync(SendNotificationRequest request, CancellationToken ct)
    {
        var tenantId = tenant.RequireTenantId();
        request = Normalize(request);
        Validate(request);

        var requestHash = Hash(request);
        var idempotencyKey = string.IsNullOrWhiteSpace(request.IdempotencyKey) ? null : request.IdempotencyKey.Trim();

        // ---- idempotency (T11): same key + same payload => same result; same key + different payload => 409
        if (idempotencyKey is not null)
        {
            var existing = await db.Notifications.AsNoTracking()
                .Include(n => n.Deliveries).ThenInclude(d => d.Recipient)
                .FirstOrDefaultAsync(n => n.IdempotencyKey == idempotencyKey, ct);
            if (existing is not null)
            {
                if (existing.RequestHash != requestHash)
                    throw new ConflictException(AppMessages.Idempotency.KeyReused);
                return ToResponse(existing, replayed: true, Array.Empty<string>());
            }
        }

        var tenantRow = await db.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tenantId, ct)
                        ?? throw new TenantAccessDeniedException(AppMessages.Access.UnknownTenant);
        var now = clock.GetUtcNow();
        var warnings = new List<string>();

        // ---- routing (which channels)
        var route = await router.RouteAsync(request.NotificationType, request.Priority, request.Channels, ct);
        foreach (var dropped in route.DroppedBecauseDisabled)
            warnings.Add(messages.Localize(AppMessages.Warnings.ChannelSkipped, dropped));
        if (route.Channels.Count == 0)
            throw RequestValidationException.For(ValidationFields.Channels, AppMessages.Notifications.NoEnabledChannel);

        // ---- recipients' language preferences (one query)
        var userIds = request.Recipients!.Where(r => r.UserId != null).Select(r => r.UserId!).Distinct().ToList();
        var preferences = await db.UserPreferences.AsNoTracking().Where(p => userIds.Contains(p.UserId)).ToDictionaryAsync(p => p.UserId, ct);

        var data = request.Data ?? JsonDefaults.EmptyObject;
        var notification = new Notification(tenantId, idempotencyKey, request.NotificationType, request.TemplateCode, request.Priority,
            data.GetRawText(), request.CorrelationId, tenant.UserId, now);
        notification.SetRequestHash(requestHash);

        var templateCache = new Dictionary<(NotificationChannel, TemplateLanguage), Domain.Templates.NotificationTemplate?>();

        foreach (var r in request.Recipients!)
        {
            var language = r.Language
                           ?? (r.UserId is not null && preferences.TryGetValue(r.UserId, out var pref) ? pref.Language : null)
                           ?? tenantRow.DefaultLanguage;

            var recipient = notification.AddRecipient(r.UserId, r.Email, r.Phone, r.DeviceToken, language);

            foreach (var channel in route.Channels)
            {
                var address = recipient.AddressFor(channel);
                if (string.IsNullOrWhiteSpace(address))
                {
                    warnings.Add(messages.Localize(AppMessages.Warnings.RecipientNoAddress, Describe(r), channel));
                    continue;
                }

                if (!templateCache.TryGetValue((channel, language), out var template))
                {
                    template = await templates.ResolveAsync(tenantId, request.TemplateCode, channel, language, tenantRow.DefaultLanguage, ct);
                    templateCache[(channel, language)] = template;
                }
                if (template is null)
                    throw RequestValidationException.For(nameof(request.TemplateCode), AppMessages.Notifications.TemplateNotFound,
                        request.TemplateCode, channel, language, tenantRow.DefaultLanguage);

                var rendered = TemplateRenderer.Render(template, data, htmlEncodeValues: channel == NotificationChannel.Email);
                var setting = route.Settings[channel];
                var delivery = notification.AddDelivery(recipient, channel, setting.MaxAttempts, now);
                delivery.SetRenderedContent(template.Id, template.Version, template.Language, address, rendered.Subject, rendered.Body);
            }
        }

        if (notification.Deliveries.Count == 0)
            throw RequestValidationException.For(nameof(request.Recipients), AppMessages.Notifications.NoReachableRecipient);

        await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            await ApplyQuotasAsync(tenantRow.QuotaExceededPolicy, notification, now, warnings, token);

            db.Notifications.Add(notification);
            db.OutboxMessages.Add(new OutboxMessage(tenantId, OutboxTypeDeliveriesQueued,
                JsonSerializer.Serialize(new { notificationId = notification.Id, deliveryIds = notification.Deliveries.Select(d => d.Id) }), now));

            try
            {
                await db.SaveChangesAsync(token);
            }
            catch (DbUpdateException) when (idempotencyKey is not null)
            {
                // Two concurrent requests with the same key: the unique index let only one win.
                throw new ConflictException(AppMessages.Idempotency.Concurrent);
            }
            return true;
        }, ct);

        dispatchSignal.Notify();
        return ToResponse(notification, replayed: false, warnings);
    }

    /// <summary>
    /// Quotas count DELIVERIES (what providers bill), per channel and for "all channels". Consumed atomically inside the
    /// transaction. Reject → 429 for the whole request; Defer → deliveries over quota wait for the next period.
    /// </summary>
    private async Task ApplyQuotasAsync(QuotaExceededPolicy policy, Notification notification, DateTimeOffset now, List<string> warnings, CancellationToken ct)
    {
        var quotas = await db.Quotas.AsNoTracking().ToListAsync(ct);
        if (quotas.Count == 0) return;

        foreach (var quota in quotas)
        {
            var affected = notification.Deliveries.Where(d => quota.Channel is null || d.Channel == quota.Channel).ToList();
            if (affected.Count == 0) continue;

            var ok = await quotaCounter.TryConsumeAsync(notification.TenantId, quota.ChannelKey,
                NotificationQuota.PeriodKey(quota.Period, now), affected.Count, quota.Limit, ct);
            if (ok) continue;

            object scope = quota.Channel is { } quotaChannel ? quotaChannel : AppMessages.Phrases.AllChannels;
            if (policy == QuotaExceededPolicy.Reject)
                throw new QuotaExceededException(AppMessages.Quotas.Exceeded, quota.Period, scope, quota.Limit, affected.Count);

            var nextPeriod = NextPeriodStart(quota.Period, now);
            foreach (var delivery in affected)
                delivery.Defer(nextPeriod, AppMessages.Reasons.QuotaExhausted.Format(quota.Period, scope), now);
            warnings.Add(messages.Localize(AppMessages.Warnings.QuotaDeferred, quota.Period, scope, affected.Count, nextPeriod));
        }
    }

    private static DateTimeOffset NextPeriodStart(QuotaPeriod period, DateTimeOffset now)
    {
        var utc = now.UtcDateTime;
        return period == QuotaPeriod.Daily
            ? new DateTimeOffset(utc.Date.AddDays(1), TimeSpan.Zero)
            : new DateTimeOffset(new DateTime(utc.Year, utc.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(1), TimeSpan.Zero);
    }

    /// <summary>Cancels deliveries that have not been handed to a provider yet.</summary>
    public async Task<int> CancelAsync(Guid id, CancellationToken ct)
    {
        tenant.RequireTenantId();
        var n = await db.Notifications.Include(x => x.Deliveries).FirstOrDefaultAsync(x => x.Id == id, ct)
                ?? throw new NotFoundException(ResourceType.Notification, id);
        var now = clock.GetUtcNow();
        var cancelled = n.Deliveries.Count(d => d.TryCancel(now));
        await db.SaveChangesAsync(ct);
        return cancelled;
    }

    public async Task RequeueAsync(Guid deliveryId, CancellationToken ct)
    {
        var tenantId = tenant.RequireTenantId();
        var delivery = await db.Deliveries.FirstOrDefaultAsync(d => d.Id == deliveryId, ct) ?? throw new NotFoundException(ResourceType.Delivery, deliveryId);
        var now = clock.GetUtcNow();
        delivery.Requeue(now);
        db.OutboxMessages.Add(new OutboxMessage(tenantId, OutboxTypeDeliveriesQueued,
            JsonSerializer.Serialize(new { notificationId = delivery.NotificationId, deliveryIds = new[] { delivery.Id } }), now));
        await db.SaveChangesAsync(ct);
        dispatchSignal.Notify();
    }

    // ------------------------------------------------------------------ helpers

    /// <summary>Accepts both the spec's single "recipient" object and the "recipients" array.</summary>
    private static SendNotificationRequest Normalize(SendNotificationRequest r)
    {
        if (r.Recipient is null) return r with { Recipients = r.Recipients ?? Array.Empty<RecipientRequest>() };
        var all = (r.Recipients ?? Array.Empty<RecipientRequest>()).Append(r.Recipient).ToList();
        return r with { Recipients = all, Recipient = null };
    }

    private static void Validate(SendNotificationRequest r)
    {
        var errors = new List<ValidationError>();
        if (string.IsNullOrWhiteSpace(r.NotificationType))
            errors.Add(ValidationError.Of(nameof(r.NotificationType), AppMessages.Validation.Required, nameof(r.NotificationType)));
        else if (r.NotificationType.Length > MaxKeyLength)
            errors.Add(ValidationError.Of(nameof(r.NotificationType), AppMessages.Validation.TooLong, nameof(r.NotificationType)));
        if (string.IsNullOrWhiteSpace(r.TemplateCode))
            errors.Add(ValidationError.Of(nameof(r.TemplateCode), AppMessages.Validation.Required, nameof(r.TemplateCode)));
        if (r.Recipients is null || r.Recipients.Count == 0)
            errors.Add(ValidationError.Of(nameof(r.Recipients), AppMessages.Notifications.RecipientRequired));
        else if (r.Recipients.Count > MaxRecipientsPerRequest)
            errors.Add(ValidationError.Of(nameof(r.Recipients), AppMessages.Notifications.TooManyRecipients, MaxRecipientsPerRequest));
        else if (r.Recipients.Any(x => x.UserId is null && x.Email is null && x.Phone is null && x.DeviceToken is null))
            errors.Add(ValidationError.Of(nameof(r.Recipients), AppMessages.Notifications.RecipientAddressRequired));
        if (r.IdempotencyKey is { Length: > MaxKeyLength })
            errors.Add(ValidationError.Of(nameof(r.IdempotencyKey), AppMessages.Validation.TooLong, nameof(r.IdempotencyKey)));
        if (r.Data is { ValueKind: not (JsonValueKind.Object or JsonValueKind.Null or JsonValueKind.Undefined) })
            errors.Add(ValidationError.Of(nameof(r.Data), AppMessages.Validation.JsonObjectRequired, nameof(r.Data)));
        if (errors.Count > 0) throw new RequestValidationException(errors);
    }

    /// <summary>SHA-256 over the canonical request WITHOUT the idempotency key.</summary>
    private static string Hash(SendNotificationRequest r)
    {
        var canonical = JsonSerializer.Serialize(r with { IdempotencyKey = null, TenantId = null }, HashJson);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
    }

    private static SendNotificationResponse ToResponse(Notification n, bool replayed, IReadOnlyList<string> warnings) =>
        new(n.Id, replayed, n.Deliveries.Select(d => new DeliverySummaryDto(d.Id, d.Recipient?.UserId, d.Channel, d.Status, d.NextAttemptAt)).ToList(), warnings);

    private static object Describe(RecipientRequest r) => r.UserId ?? r.Email ?? r.Phone ?? (object)AppMessages.Phrases.DeviceRecipient;
}
