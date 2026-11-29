using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NotificationGateway.Application.Abstractions;
using NotificationGateway.Application.Dispatching;

namespace NotificationGateway.Infrastructure.Workers;

/// <summary>Finds deliveries whose worker died (lease expired) and recovers them safely (retry or Uncertain).</summary>
public sealed class LeaseRecoveryWorker(IServiceScopeFactory scopes, ILogger<LeaseRecoveryWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                IReadOnlyList<Guid> expired;
                using (var scope = scopes.CreateScope())
                    expired = await scope.ServiceProvider.GetRequiredService<IDeliveryLeaseStore>().FindExpiredLeasesAsync(100, stoppingToken);

                foreach (var id in expired)
                {
                    using var scope = scopes.CreateScope();
                    try { await scope.ServiceProvider.GetRequiredService<DeliveryProcessor>().RecoverExpiredLeaseAsync(id, stoppingToken); }
                    catch (DbUpdateConcurrencyException) { /* another instance recovered it */ }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogError(ex, "Lease recovery error"); }

            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
        }
    }
}
