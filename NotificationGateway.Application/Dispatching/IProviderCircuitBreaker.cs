using NotificationGateway.Domain.Enums;
using NotificationGateway.Domain.Providers;

namespace NotificationGateway.Application.Dispatching;

/// <summary>Decides whether a provider configuration may be called now, and learns from every call's outcome.</summary>
public interface IProviderCircuitBreaker
{
    /// <summary>Loads (or starts) the health row and asks whether a call is allowed; an expired open circuit moves to half-open.</summary>
    Task<CircuitPermit> RequestAsync(TenantProviderConfiguration configuration, DateTimeOffset now, CancellationToken cancellationToken);

    void Record(CircuitPermit permit, AttemptOutcome outcome, string? error, long latencyMs, DateTimeOffset completedAt);
}

/// <param name="Health">Tracked health row; changes are saved with the delivery.</param>
/// <param name="Reason">Why the call is not allowed (null when allowed).</param>
public sealed record CircuitPermit(ProviderHealth Health, bool Allowed, string? Reason);
