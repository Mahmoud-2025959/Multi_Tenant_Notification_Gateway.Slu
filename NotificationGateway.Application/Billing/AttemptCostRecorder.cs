using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Abstractions;
using NotificationGateway.Domain.Notifications;
using NotificationGateway.Domain.Providers;

namespace NotificationGateway.Application.Billing;

/// <summary>
/// Price used for a call: the account's negotiated price if it has one, otherwise the catalog list price at this moment.
/// Internal channels cost 0. The units come from <see cref="IBillableUnitsCalculator"/> (SMS = segments).
/// </summary>
public sealed class AttemptCostRecorder(IApplicationDbContext db, IBillableUnitsCalculator units) : IAttemptCostRecorder
{
    public async Task RecordAsync(DeliveryAttempt attempt, NotificationDelivery delivery, TenantProviderConfiguration configuration, CancellationToken cancellationToken)
    {
        var (unitCost, currency) = await PriceOfAsync(configuration, cancellationToken);
        if (unitCost is null && BillableUnits.IsInternal(delivery.Channel)) unitCost = 0m;
        attempt.RecordCost(units.For(delivery.Channel, delivery.Body), unitCost, currency);
    }

    private async Task<(decimal? UnitCost, string? Currency)> PriceOfAsync(TenantProviderConfiguration configuration, CancellationToken cancellationToken)
    {
        if (configuration.CostPerMessage is not null) return (configuration.CostPerMessage, configuration.CostCurrency);

        var listPrice = await db.NotificationProviders.AsNoTracking()
            .Where(p => p.Key == configuration.ProviderKey)
            .Select(p => new { p.EstimatedCostPerMessage, p.CostCurrency })
            .FirstOrDefaultAsync(cancellationToken);
        return (listPrice?.EstimatedCostPerMessage, listPrice?.CostCurrency);
    }
}
