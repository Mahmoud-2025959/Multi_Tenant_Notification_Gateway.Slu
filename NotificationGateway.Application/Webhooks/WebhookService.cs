using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NotificationGateway.Application.Abstractions;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Webhooks;

namespace NotificationGateway.Application.Webhooks;

/// <summary>
/// Inbound provider callbacks. Order of checks matters:
///  1. The unguessable public token identifies the webhook → tenant + provider configuration (ownership BEFORE payload).
///  2. Signature verified with that webhook's secret (current, or previous within the rotation grace period).
///  3. Each event recorded once (replay protection).
///  4. A delivery is updated only if its ProviderMessageId belongs to that same tenant AND configuration.
///  5. State changes go through the domain (out-of-order receipts never move a terminal state backwards).
/// </summary>
public sealed class WebhookService(
    IApplicationDbContext db,
    ITenantContext tenantContext,
    ISecretProtector protector,
    IWebhookEventStore eventStore,
    IEnumerable<IProviderWebhookHandler> handlers,
    TimeProvider clock,
    ILogger<WebhookService> logger)
{
    /// <summary>Meta's subscription handshake sends hub.mode=subscribe.</summary>
    public const string SubscribeMode = "subscribe";

    /// <summary>Random bytes in the public URL token and in a generated signing secret.</summary>
    private const int PublicTokenBytes = 32;

    private readonly Dictionary<string, IProviderWebhookHandler> _handlers =
        handlers.ToDictionary(h => h.ProviderName, StringComparer.OrdinalIgnoreCase);

    public async Task<WebhookResult> HandleAsync(string providerKey, string publicToken, WebhookRequest request, CancellationToken ct)
    {
        if (!_handlers.TryGetValue(providerKey, out var handler)) throw new NotFoundException(ResourceType.Webhook, providerKey);

        NotificationWebhook? webhook;
        using (tenantContext.BeginSystemScope())
        {
            webhook = await db.Webhooks.AsNoTracking()
                .FirstOrDefaultAsync(w => w.PublicToken == publicToken && w.ProviderKey == providerKey && w.IsActive, ct);
        }
        if (webhook is null) throw new NotFoundException(ResourceType.Webhook, nameof(publicToken));

        using var tenantScope = tenantContext.BeginScope(webhook.TenantId);
        var now = clock.GetUtcNow();

        if (!VerifyWithAnySecret(handler, request, webhook, now))
        {
            logger.LogWarning("Rejected {Provider} callback with an invalid signature for webhook {WebhookId}", providerKey, webhook.Id);
            throw new WebhookSignatureException();
        }

        var receipts = handler.Parse(request);
        int applied = 0, duplicates = 0, unmatched = 0;

        foreach (var receipt in receipts)
        {
            if (!await eventStore.TryRecordAsync(providerKey, receipt.EventId, webhook.TenantId, now, ct))
            {
                duplicates++;
                continue;
            }

            var delivery = await db.Deliveries.FirstOrDefaultAsync(d =>
                d.LastProviderConfigurationId == webhook.ProviderConfigurationId && d.ProviderMessageId == receipt.ProviderMessageId, ct);
            if (delivery is null)
            {
                unmatched++;
                continue;
            }

            var changed = receipt.Status switch
            {
                ReceiptStatus.Delivered => delivery.ConfirmDelivered(receipt.OccurredAt ?? now, now),
                ReceiptStatus.Failed => delivery.ConfirmFailedByProvider(receipt.Reason ?? AppMessages.Reasons.ProviderReportedUndeliverable.Format(), now),
                _ => false
            };
            if (changed) applied++;
        }

        await db.SaveChangesAsync(ct);
        return new WebhookResult(receipts.Count, applied, duplicates, unmatched);
    }

    /// <summary>
    /// Subscription verification handshake (Meta: GET ?hub.mode=subscribe&amp;hub.verify_token=..&amp;hub.challenge=..).
    /// The verify token configured at the provider is the webhook's own public token, so no extra secret is needed.
    /// Returns the challenge to echo, or null (→ 404) when the webhook/token does not match.
    /// </summary>
    public async Task<string?> VerifySubscriptionAsync(string providerKey, string publicToken, string? mode, string? verifyToken, string? challenge,
        CancellationToken ct)
    {
        if (mode != SubscribeMode || string.IsNullOrEmpty(challenge) || verifyToken != publicToken) return null;
        using var systemScope = tenantContext.BeginSystemScope();
        var exists = await db.Webhooks.AsNoTracking().AnyAsync(w => w.PublicToken == publicToken && w.ProviderKey == providerKey && w.IsActive, ct);
        return exists ? challenge : null;
    }

    private bool VerifyWithAnySecret(IProviderWebhookHandler handler, WebhookRequest request, NotificationWebhook webhook, DateTimeOffset now)
    {
        var binding = SecretBindings.Webhook(webhook.Id);
        if (handler.Verify(request, protector.Unprotect(webhook.EncryptedSigningSecret, binding))) return true;
        return webhook.PreviousEncryptedSigningSecret is not null && webhook.PreviousSecretValidUntil > now
               && handler.Verify(request, protector.Unprotect(webhook.PreviousEncryptedSigningSecret, binding));
    }

    // ------------------------------------------------------------------ registration (tenant admin)

    private static readonly Dictionary<string, Func<IQueryable<NotificationWebhook>, bool, IQueryable<NotificationWebhook>>> WebhookSort = PagingExtensions.Fields(
        (SortFields.CreatedAt, PagingExtensions.By<NotificationWebhook, DateTimeOffset>(w => w.CreatedAt)),
        (SortFields.ProviderKey, PagingExtensions.By<NotificationWebhook, string>(w => w.ProviderKey)),
        (SortFields.IsActive, PagingExtensions.By<NotificationWebhook, bool>(w => w.IsActive)));

    public async Task<PagedResult<WebhookRegistrationDto>> ListAsync(WebhookListQuery q, CancellationToken ct)
    {
        tenantContext.RequireTenantId();
        var query = db.Webhooks.AsNoTracking();
        if (q.IsActive is not null) query = query.Where(w => w.IsActive == q.IsActive);
        if (q.ProviderConfigurationId is not null) query = query.Where(w => w.ProviderConfigurationId == q.ProviderConfigurationId);
        if (q.Term is { } term) query = query.Where(w => w.ProviderKey.Contains(term));
        var page = await query.SortBy(q, WebhookSort, SortFields.CreatedAt, defaultDescending: false).ToPagedAsync(q, ct);
        return page.Map(w => new WebhookRegistrationDto(w.Id, w.ProviderConfigurationId, w.ProviderKey, Path(w), w.IsActive, w.CreatedAt));
    }

    public async Task<WebhookSecretDto> CreateAsync(CreateWebhookRequest request, CancellationToken ct)
    {
        var tenantId = tenantContext.RequireTenantId();
        var config = await db.ProviderConfigurations.AsNoTracking().FirstOrDefaultAsync(c => c.Id == request.ProviderConfigurationId, ct)
                     ?? throw new NotFoundException(ResourceType.ProviderConfiguration, request.ProviderConfigurationId);
        if (!_handlers.ContainsKey(config.ProviderKey))
            throw RequestValidationException.For(nameof(request.ProviderConfigurationId), AppMessages.Webhooks.NoReceipts, config.ProviderKey);

        var secret = string.IsNullOrWhiteSpace(request.SigningSecret) ? RandomToken(PublicTokenBytes) : request.SigningSecret.Trim();
        var webhook = new NotificationWebhook(tenantId, config.Id, config.ProviderKey, RandomToken(PublicTokenBytes), MessageFormatting.PendingSecret, clock.GetUtcNow());
        // Bind the envelope to the webhook id so it cannot be copied to another webhook row.
        webhook.RotateSecret(protector.Protect(secret, SecretBindings.Webhook(webhook.Id)), TimeSpan.Zero, clock.GetUtcNow());

        db.Webhooks.Add(webhook);
        await db.SaveChangesAsync(ct);
        return new WebhookSecretDto(webhook.Id, Path(webhook), secret);
    }

    public async Task<WebhookSecretDto> RotateSecretAsync(Guid id, RotateWebhookSecretRequest request, CancellationToken ct)
    {
        var webhook = await db.Webhooks.FirstOrDefaultAsync(w => w.Id == id, ct) ?? throw new NotFoundException(ResourceType.Webhook, id);
        var secret = string.IsNullOrWhiteSpace(request.SigningSecret) ? RandomToken(PublicTokenBytes) : request.SigningSecret.Trim();
        webhook.RotateSecret(protector.Protect(secret, SecretBindings.Webhook(webhook.Id)),
            TimeSpan.FromMinutes(Math.Clamp(request.GracePeriodMinutes, 0, 7 * 24 * 60)), clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        return new WebhookSecretDto(webhook.Id, Path(webhook), secret);
    }

    public async Task DeactivateAsync(Guid id, CancellationToken ct)
    {
        var webhook = await db.Webhooks.FirstOrDefaultAsync(w => w.Id == id, ct) ?? throw new NotFoundException(ResourceType.Webhook, id);
        webhook.Deactivate();
        await db.SaveChangesAsync(ct);
    }

    private static string Path(NotificationWebhook w) => $"/{WebhookRoutes.Base}/{w.ProviderKey}/{w.PublicToken}";

    private static string RandomToken(int bytes) =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(bytes)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
