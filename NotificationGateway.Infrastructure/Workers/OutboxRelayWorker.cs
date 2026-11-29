using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NotificationGateway.Application.Abstractions;
using NotificationGateway.Application.Dispatching;
using NotificationGateway.Infrastructure.Messaging;
using NotificationGateway.Infrastructure.Persistence;

namespace NotificationGateway.Infrastructure.Workers;

/// <summary>
/// Transactional outbox relay: publishes committed outbox rows to RabbitMQ. If the broker is down the row stays
/// pending and is retried; dispatchers still find the work by polling, so nothing is lost either way.
/// </summary>
public sealed class OutboxRelayWorker(
    IServiceScopeFactory scopes,
    IMessageBusPublisher bus,
    DispatchSignal signal,
    TimeProvider clock,
    ILogger<OutboxRelayWorker> logger) : BackgroundService
{
    private const int MaxBrokerAttempts = 10;
    private const int RetryDelayStepSeconds = 5;
    private const int MaxRetryDelaySeconds = 300;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var published = 0;
            try
            {
                using var scope = scopes.CreateScope();
                var tenant = scope.ServiceProvider.GetRequiredService<ITenantContext>();
                var db = scope.ServiceProvider.GetRequiredService<NotificationGatewayDbContext>();
                using var tenantScope = tenant.BeginSystemScope();

                var now = clock.GetUtcNow();
                var pending = await db.OutboxMessages
                    .Where(m => m.ProcessedAt == null && (m.LockedUntil == null || m.LockedUntil <= now))
                    .OrderBy(m => m.OccurredAt)
                    .Take(100)
                    .ToListAsync(stoppingToken);

                foreach (var message in pending)
                {
                    // The message is only a wake-up: the delivery row is already committed and the dispatcher polls the DB.
                    // So when the broker is switched off, or keeps failing, the local signal is enough and the message is
                    // closed instead of being retried forever.
                    if (!bus.IsEnabled)
                    {
                        signal.Notify();
                        message.MarkProcessed(clock.GetUtcNow());
                        published++;
                    }
                    else if (bus.TryPublish(message.Type, message.Payload))
                    {
                        message.MarkProcessed(clock.GetUtcNow());
                        published++;
                    }
                    else if (message.Attempts + 1 >= MaxBrokerAttempts)
                    {
                        signal.Notify();
                        message.MarkProcessed(clock.GetUtcNow());
                        logger.LogWarning("Outbox message {MessageId} not published after {Attempts} attempts; relying on DB polling.",
                            message.Id, MaxBrokerAttempts);
                    }
                    else
                    {
                        message.MarkFailed(InfrastructureMessages.BrokerUnavailable.Format(), clock.GetUtcNow().AddSeconds(Math.Min(MaxRetryDelaySeconds, RetryDelayStepSeconds * (message.Attempts + 1))));
                        signal.Notify();   // still wake the local dispatcher
                    }
                }
                if (pending.Count > 0) await db.SaveChangesAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogError(ex, "Outbox relay error"); }

            if (published == 0) await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
        }
    }
}
