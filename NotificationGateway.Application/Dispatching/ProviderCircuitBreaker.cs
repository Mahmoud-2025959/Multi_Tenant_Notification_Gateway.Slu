using NotificationGateway.Application.Common;
using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Abstractions;
using NotificationGateway.Domain.Enums;
using NotificationGateway.Domain.Providers;

namespace NotificationGateway.Application.Dispatching;

/// <summary>
/// Per provider configuration: after <see cref="CircuitBreakerOptions.FailureThreshold"/> consecutive failures the circuit
/// opens for <see cref="CircuitBreakerOptions.OpenSeconds"/> and the provider is skipped (no attempt consumed).
/// A rejected recipient is NOT a provider failure: the provider worked, the address was bad.
/// </summary>
public sealed class ProviderCircuitBreaker(IApplicationDbContext db, CircuitBreakerOptions options) : IProviderCircuitBreaker
{
    public async Task<CircuitPermit> RequestAsync(TenantProviderConfiguration configuration, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var health = await db.ProviderHealth.FirstOrDefaultAsync(h => h.ProviderConfigurationId == configuration.Id, cancellationToken);
        if (health is null)
        {
            health = new ProviderHealth(configuration.Id);
            db.ProviderHealth.Add(health);
        }

        if (!health.AllowsCall(now))
            return new CircuitPermit(health, false, AppMessages.Reasons.CircuitOpen.Format(configuration.ProviderKey, health.OpenUntil));

        if (health.State == ProviderCircuitState.Open) health.MoveToHalfOpen();
        return new CircuitPermit(health, true, null);
    }

    public void Record(CircuitPermit permit, AttemptOutcome outcome, string? error, long latencyMs, DateTimeOffset completedAt)
    {
        if (outcome is AttemptOutcome.Accepted or AttemptOutcome.RecipientRejected)
            permit.Health.RecordSuccess(latencyMs, completedAt);
        else
            permit.Health.RecordFailure(latencyMs, error ?? outcome.ToString(), completedAt,
                options.FailureThreshold, TimeSpan.FromSeconds(options.OpenSeconds));
    }
}
