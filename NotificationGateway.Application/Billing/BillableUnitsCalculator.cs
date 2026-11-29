using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Billing;

/// <summary>Picks the first registered policy that applies to the channel; falls back to one unit per message.</summary>
public sealed class BillableUnitsCalculator(IEnumerable<IBillableUnitsPolicy> policies) : IBillableUnitsCalculator
{
    private static readonly IBillableUnitsPolicy Fallback = new PerMessagePolicy();
    private readonly IReadOnlyList<IBillableUnitsPolicy> _policies = policies.Where(p => p is not PerMessagePolicy).ToList();

    public int For(NotificationChannel channel, string? body) =>
        (_policies.FirstOrDefault(p => p.AppliesTo(channel)) ?? Fallback).UnitsFor(body);
}
