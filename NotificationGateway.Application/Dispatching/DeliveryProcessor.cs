using NotificationGateway.Application.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NotificationGateway.Application.Abstractions;
using NotificationGateway.Application.Billing;
using NotificationGateway.Application.Providers;
using NotificationGateway.Domain.Enums;
using NotificationGateway.Domain.Notifications;
using NotificationGateway.Domain.Providers;

namespace NotificationGateway.Application.Dispatching;

/// <summary>
/// Processes ONE leased delivery: tenant policy → user preferences → provider chain with fallback → classification.
/// It only orchestrates; each decision lives in its own collaborator:
/// <see cref="IDeliveryPreferenceGate"/> (preferences), <see cref="IProviderCircuitBreaker"/> (skip failing providers),
/// <see cref="IProviderCallExecutor"/> (the provider call itself), <see cref="IAttemptCostRecorder"/> (price snapshot).
///
/// Fallback rules (docs/Notification_Routing_and_Fallback.md):
///  * TransientFailure / ProviderFailure → immediately try the next provider in the chain (same round).
///  * RecipientRejected → Failed. Another provider would reject the same address; no fallback.
///  * Uncertain (timeout after the request left us) → NO fallback unless the provider de-duplicates by idempotency key,
///    because a second provider could deliver a duplicate SMS. Wait for a receipt/reconciliation instead.
///  * Whole chain failed → retry later with exponential backoff, until MaxAttempts → DeadLettered.
///  * Open circuit → provider skipped without consuming an attempt.
/// </summary>
public sealed class DeliveryProcessor(
    IApplicationDbContext db,
    ITenantContext tenantContext,
    IProviderRegistry registry,
    ProviderResolver providerResolver,
    IDeliveryPreferenceGate preferenceGate,
    IProviderCircuitBreaker circuitBreaker,
    IProviderCallExecutor callExecutor,
    IAttemptCostRecorder costRecorder,
    TimeProvider clock,
    ILogger<DeliveryProcessor> logger)
{
    public async Task<ProcessResult> ProcessAsync(Guid deliveryId, string workerId, CancellationToken ct)
    {
        var delivery = await LoadLeasedDeliveryAsync(deliveryId, ct);
        if (delivery is null || delivery.Status != DeliveryStatus.Processing || delivery.LockedBy != workerId)
            return ProcessResult.Skipped;

        // From here on every query and write is constrained to the delivery's own tenant.
        using var tenantScope = tenantContext.BeginScope(delivery.TenantId);
        using var logScope = logger.BeginScope(new Dictionary<string, object> { [LogProperties.TenantId] = delivery.TenantId, [LogProperties.DeliveryId] = delivery.Id });

        var now = clock.GetUtcNow();
        var tenant = await db.Tenants.AsNoTracking().FirstAsync(t => t.Id == delivery.TenantId, ct);
        var setting = await db.ChannelSettings.AsNoTracking().FirstOrDefaultAsync(s => s.Channel == delivery.Channel, ct);

        // ---- tenant policy always wins
        if (!tenant.IsActive || setting is not { IsEnabled: true })
        {
            delivery.Suppress(!tenant.IsActive ? AppMessages.Reasons.TenantInactive.Format() : AppMessages.Reasons.ChannelDisabled.Format(delivery.Channel), now);
            return await SaveAsync(ProcessResult.Suppressed, ct);
        }

        // ---- user preferences (opt-outs, preferred channels, quiet hours), with critical override
        if (await preferenceGate.ApplyAsync(delivery, tenant, now, ct) is { } preferenceResult)
            return await SaveAsync(preferenceResult, ct);

        // ---- provider chain (primary + fallbacks)
        var chain = await providerResolver.ResolveChainAsync(delivery.Channel, ct);
        if (chain.Count == 0)
        {
            delivery.DeadLetter(AppMessages.Reasons.NoActiveProvider.Format(delivery.Channel), now);
            return await SaveAsync(ProcessResult.DeadLettered, ct);
        }

        return await RunChainAsync(delivery, setting, chain, ct);
    }

    /// <summary>Recovers a delivery whose worker died while holding the lease.</summary>
    public async Task RecoverExpiredLeaseAsync(Guid deliveryId, CancellationToken ct)
    {
        NotificationDelivery? delivery;
        using (tenantContext.BeginSystemScope())
            delivery = await db.Deliveries.FirstOrDefaultAsync(d => d.Id == deliveryId, ct);

        var now = clock.GetUtcNow();
        if (delivery is null || delivery.Status != DeliveryStatus.Processing || delivery.LockedUntil is null || delivery.LockedUntil > now) return;

        using var tenantScope = tenantContext.BeginScope(delivery.TenantId);
        var supportsIdempotency = false;
        if (delivery.InFlightProviderConfigurationId is { } configId)
        {
            var key = await db.ProviderConfigurations.AsNoTracking().Where(c => c.Id == configId).Select(c => c.ProviderKey).FirstOrDefaultAsync(ct);
            supportsIdempotency = key is not null && registry.TryGet(key, out var adapter) && adapter.Descriptor.Supports(ProviderCapabilities.IdempotencyKey);

            // Close the dangling attempt row so history shows what happened.
            var dangling = await db.DeliveryAttempts.Where(a => a.DeliveryId == delivery.Id && a.Outcome == null).ToListAsync(ct);
            foreach (var a in dangling)
                a.Complete(AttemptOutcome.Uncertain, null, AppMessages.Reasons.WorkerCrashed.Code, AppMessages.Reasons.WorkerCrashed.Format(), null, now);
        }

        delivery.RecoverExpiredLease(supportsIdempotency, now);
        await db.SaveChangesAsync(ct);
        logger.LogWarning("Recovered expired lease for delivery {DeliveryId}; new status {Status}", delivery.Id, delivery.Status);
    }

    // ------------------------------------------------------------------ provider chain

    private async Task<ProcessResult> RunChainAsync(NotificationDelivery delivery, TenantChannelSetting setting,
        IReadOnlyList<ResolvedProvider> chain, CancellationToken ct)
    {
        var round = new RoundState(await db.DeliveryAttempts.CountAsync(a => a.DeliveryId == delivery.Id, ct));
        var startIndex = delivery.ProviderIndex < chain.Count ? delivery.ProviderIndex : 0;

        for (var index = startIndex; index < chain.Count; index++)
        {
            if (delivery.AttemptsExhausted) return await DeadLetterAsync(delivery, round.LastError, ct);

            var (config, adapter) = (chain[index].Configuration, chain[index].Adapter);
            var now = clock.GetUtcNow();
            var permit = await circuitBreaker.RequestAsync(config, now, ct);
            if (!permit.Allowed)
            {
                round.LastError = permit.Reason!;
                db.DeliveryAttempts.Add(SkippedAttempt(delivery, round.NextAttemptNumber(), config, now, permit.Reason!));
                continue;
            }

            var (attempt, result) = await CallAsync(delivery, config, adapter, setting, permit, round, ct);
            var outcome = await ApplyOutcomeAsync(delivery, setting, config, adapter, index, attempt, result, ct);
            if (outcome is not null) return outcome.Value;

            round.LastError = AppMessages.Reasons.ProviderError.Format(config.ProviderKey, result.ErrorCode, result.ErrorMessage).Trim();
            logger.LogWarning("Provider {Provider} failed ({Outcome}); trying next provider", config.ProviderKey, result.Outcome);
        }

        return await RetryRoundAsync(delivery, setting, round, ct);
    }

    /// <summary>Write-ahead: the "call in flight" state is committed BEFORE calling the provider (crash recovery, T12).</summary>
    private async Task<(DeliveryAttempt Attempt, NotificationResult Result)> CallAsync(NotificationDelivery delivery, TenantProviderConfiguration config,
        INotificationProvider adapter, TenantChannelSetting setting, CircuitPermit permit, RoundState round, CancellationToken ct)
    {
        var startedAt = clock.GetUtcNow();
        delivery.MarkCallInFlight(config.Id, config.ProviderKey, startedAt);
        var attempt = new DeliveryAttempt(delivery.TenantId, delivery.Id, round.NextAttemptNumber(), config.Id, config.ProviderKey, startedAt);
        db.DeliveryAttempts.Add(attempt);
        await db.SaveChangesAsync(ct);
        round.CalledAny = true;

        var result = await callExecutor.ExecuteAsync(adapter, delivery, config, setting.ProviderTimeoutSeconds, ct);
        var completedAt = clock.GetUtcNow();
        attempt.Complete(result.Outcome, result.ProviderMessageId, result.ErrorCode, result.ErrorMessage, result.HttpStatus, completedAt);
        if (result.Outcome is AttemptOutcome.Accepted or AttemptOutcome.Uncertain)
            await costRecorder.RecordAsync(attempt, delivery, config, ct);   // Uncertain: the provider may have billed it

        circuitBreaker.Record(permit, result.Outcome, result.ErrorMessage ?? result.ErrorCode,
            (long)(completedAt - startedAt).TotalMilliseconds, completedAt);
        return (attempt, result);
    }

    /// <summary>Final result for this delivery, or null when the next provider in the chain should be tried.</summary>
    private async Task<ProcessResult?> ApplyOutcomeAsync(NotificationDelivery delivery, TenantChannelSetting setting, TenantProviderConfiguration config,
        INotificationProvider adapter, int index, DeliveryAttempt attempt, NotificationResult result, CancellationToken ct)
    {
        var completedAt = attempt.CompletedAt ?? clock.GetUtcNow();
        switch (result.Outcome)
        {
            case AttemptOutcome.Accepted:
                var synchronous = adapter.Descriptor.Supports(ProviderCapabilities.SynchronousDelivery);
                delivery.RecordAccepted(result.ProviderMessageId, synchronous, completedAt);
                logger.LogInformation("Delivery accepted by {Provider}", config.ProviderKey);
                return await SaveAsync(synchronous ? ProcessResult.Delivered : ProcessResult.Sent, ct);

            case AttemptOutcome.RecipientRejected:
                delivery.Fail(AppMessages.Reasons.ProviderError.Format(config.ProviderKey, result.ErrorCode, result.ErrorMessage).Trim(), completedAt);
                return await SaveAsync(ProcessResult.Failed, ct);

            case AttemptOutcome.Uncertain when adapter.Descriptor.Supports(ProviderCapabilities.IdempotencyKey):
                // Safe to retry the SAME provider: it will de-duplicate on our idempotency key.
                delivery.ScheduleRetry(index, chainExhausted: false, NextRetryAt(delivery, setting, completedAt),
                    AppMessages.Reasons.UncertainRetrySameKey.Format(config.ProviderKey), completedAt);
                return await SaveAsync(ProcessResult.Retrying, ct);

            case AttemptOutcome.Uncertain:
                delivery.MarkUncertain(AppMessages.Reasons.UncertainNoFailover.Format(config.ProviderKey, result.ErrorMessage ?? (object)AppMessages.Phrases.OutcomeUnknown), completedAt);
                logger.LogWarning("Delivery outcome uncertain on {Provider}", config.ProviderKey);
                return await SaveAsync(ProcessResult.Uncertain, ct);

            default:   // TransientFailure, ProviderFailure → fall back to the next provider now
                await db.SaveChangesAsync(ct);
                return null;
        }
    }

    /// <summary>Every provider in the chain failed (or was skipped) in this round.</summary>
    private async Task<ProcessResult> RetryRoundAsync(NotificationDelivery delivery, TenantChannelSetting setting, RoundState round, CancellationToken ct)
    {
        if (delivery.AttemptsExhausted) return await DeadLetterAsync(delivery, round.LastError, ct);

        var now = clock.GetUtcNow();
        delivery.ScheduleRetry(0, chainExhausted: round.CalledAny, NextRetryAt(delivery, setting, now), round.LastError, now);
        return await SaveAsync(ProcessResult.Retrying, ct);
    }

    private async Task<ProcessResult> DeadLetterAsync(NotificationDelivery delivery, string lastError, CancellationToken ct)
    {
        delivery.DeadLetter(AppMessages.Reasons.MaxAttemptsReached.Format(delivery.MaxAttempts, lastError), clock.GetUtcNow());
        return await SaveAsync(ProcessResult.DeadLettered, ct);
    }

    // ------------------------------------------------------------------ helpers

    private async Task<NotificationDelivery?> LoadLeasedDeliveryAsync(Guid deliveryId, CancellationToken ct)
    {
        // The worker does not know the tenant until the row is read.
        using (tenantContext.BeginSystemScope())
            return await db.Deliveries.Include(d => d.Notification).Include(d => d.Recipient).FirstOrDefaultAsync(d => d.Id == deliveryId, ct);
    }

    private async Task<ProcessResult> SaveAsync(ProcessResult result, CancellationToken ct)
    {
        await db.SaveChangesAsync(ct);
        return result;
    }

    private static DateTimeOffset NextRetryAt(NotificationDelivery delivery, TenantChannelSetting setting, DateTimeOffset from) =>
        from.Add(RetryPolicy.Backoff(delivery.RetryRound + 1, setting.BaseRetryDelaySeconds, setting.MaxRetryDelaySeconds));

    private static DeliveryAttempt SkippedAttempt(NotificationDelivery delivery, int number, TenantProviderConfiguration config, DateTimeOffset now, string reason)
    {
        var attempt = new DeliveryAttempt(delivery.TenantId, delivery.Id, number, config.Id, config.ProviderKey, now);
        attempt.Complete(AttemptOutcome.Skipped, null, AppMessages.Reasons.CircuitOpen.Code, reason, null, now);
        return attempt;
    }

    /// <summary>Mutable state of one pass over the provider chain.</summary>
    private sealed class RoundState(int attemptsSoFar)
    {
        private int _attemptNumber = attemptsSoFar;
        public string LastError { get; set; } = AppMessages.Reasons.AllProvidersSkipped.Format();
        public bool CalledAny { get; set; }
        public int NextAttemptNumber() => ++_attemptNumber;
    }
}
