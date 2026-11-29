using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NotificationGateway.Application.Abstractions;
using NotificationGateway.Application.Dispatching;
using NotificationGateway.Infrastructure.Messaging;

namespace NotificationGateway.Infrastructure.Workers;

/// <summary>Dispatcher loop: woken by RabbitMQ / local signal, or by the poll interval as a safety net.</summary>
public sealed class DispatcherWorker(
    IServiceScopeFactory scopes,
    DispatchSignal signal,
    IOptions<WorkerOptions> options,
    ILogger<DispatcherWorker> logger) : BackgroundService
{
    /// <summary>"{machine}:{process}:{random}", stored on leased rows so a lease can be traced to its worker.</summary>
    private readonly string _workerId = string.Join(':', Environment.MachineName, Environment.ProcessId, Guid.NewGuid().ToString("N"));

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var o = options.Value;
        logger.LogInformation("Dispatcher {WorkerId} started", _workerId);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                IReadOnlyList<Guid> leased;
                using (var scope = scopes.CreateScope())
                {
                    leased = await scope.ServiceProvider.GetRequiredService<IDeliveryLeaseStore>()
                        .LeaseDueAsync(_workerId, o.BatchSize, TimeSpan.FromSeconds(o.LeaseSeconds), stoppingToken);
                }

                if (leased.Count == 0)
                {
                    await signal.WaitAsync(TimeSpan.FromSeconds(o.PollSeconds), stoppingToken);
                    continue;
                }

                await Parallel.ForEachAsync(leased, new ParallelOptions { MaxDegreeOfParallelism = o.Parallelism, CancellationToken = stoppingToken },
                    async (id, ct) =>
                    {
                        using var scope = scopes.CreateScope();
                        try
                        {
                            await scope.ServiceProvider.GetRequiredService<DeliveryProcessor>().ProcessAsync(id, _workerId, ct);
                        }
                        catch (DbUpdateConcurrencyException)
                        {
                            logger.LogInformation("Delivery {DeliveryId} changed concurrently (e.g. cancelled); skipped.", id);
                        }
                        catch (Exception ex) when (ex is not OperationCanceledException)
                        {
                            // Lease expiry + recovery will pick it up again.
                            logger.LogError(ex, "Processing delivery {DeliveryId} failed", id);
                        }
                    });
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex)
            {
                logger.LogError(ex, "Dispatcher loop error");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }
}
