using System.Text;
using System.Threading.Channels;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace NotificationGateway.Infrastructure.Messaging;

/// <summary>
/// Consumes wake-up messages and pokes the local dispatcher loop.
/// <list type="bullet">
/// <item>Every instance gets EVERY wake-up: each one declares its own exclusive, auto-delete queue bound to the exchange
/// (a shared queue would hand each wake-up to just one instance, and a durable one piles up stale messages while the
/// gateway is down).</item>
/// <item>The queue is capped (x-max-length, drop oldest): a wake-up only means "look at the DB", so one is as good as many.</item>
/// <item>Auto-ack: losing a wake-up costs at most one poll interval; there is nothing to redeliver.</item>
/// <item>Its own connection without client auto-recovery: on any shutdown the loop disposes everything and reconnects
/// with exponential backoff, so a recovered channel and a new one can never both consume.</item>
/// </list>
/// </summary>
public sealed class RabbitMqWakeupConsumer(RabbitMqConnection rabbit, DispatchSignal signal, ILogger<RabbitMqWakeupConsumer> logger) : BackgroundService
{
    private const int MaxQueuedWakeups = 100;
    private const int MaxQueueNameLength = 200;   // AMQP limit is 255 bytes
    private const char QueueNameSeparator = '.';

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!rabbit.Options.Enabled)
        {
            logger.LogInformation("RabbitMQ disabled: dispatchers use in-process signals and DB polling only.");
            return;
        }

        var failures = 0;
        while (!stoppingToken.IsCancellationRequested)
        {
            IConnection? connection = null;
            IModel? channel = null;
            try
            {
                connection = rabbit.CreateConnection(RabbitMqOptions.ConsumerConnectionPrefix + Environment.MachineName, automaticRecovery: false);
                channel = connection.CreateModel();

                var queueName = string.Join(QueueNameSeparator, rabbit.Options.WakeupQueue, Environment.MachineName, Guid.NewGuid().ToString("N"));
                if (queueName.Length > MaxQueueNameLength) queueName = queueName[..MaxQueueNameLength];   // AMQP limit is 255 bytes
                channel.QueueDeclare(queueName, durable: false, exclusive: true, autoDelete: true, arguments: new Dictionary<string, object>
                {
                    [RabbitMqOptions.MaxLengthArgument] = MaxQueuedWakeups,
                    [RabbitMqOptions.OverflowArgument] = RabbitMqOptions.DropHeadOverflow
                });
                channel.QueueBind(queueName, rabbit.Options.Exchange, RabbitMqOptions.WakeupBindingKey);

                // Completes when the channel or the connection goes away for any reason.
                var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                channel.ModelShutdown += (_, args) => closed.TrySetResult();
                connection.ConnectionShutdown += (_, args) => closed.TrySetResult();

                var consumer = new AsyncEventingBasicConsumer(channel);
                consumer.Received += (_, _) =>
                {
                    signal.Notify();
                    return Task.CompletedTask;
                };
                consumer.ConsumerCancelled += (_, _) =>
                {
                    closed.TrySetResult();   // queue deleted by an operator, broker failover, ...
                    return Task.CompletedTask;
                };
                channel.BasicConsume(queueName, autoAck: true, consumer);

                failures = 0;
                logger.LogInformation("Listening for dispatch wake-ups on {Queue}", queueName);
                signal.Notify();   // anything published while we were disconnected is picked up by one immediate poll

                await closed.Task.WaitAsync(stoppingToken);
                if (!stoppingToken.IsCancellationRequested)
                    logger.LogWarning("RabbitMQ wake-up consumer lost its connection; reconnecting.");
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                failures++;
                logger.LogWarning("RabbitMQ consumer unavailable ({Message}); retry #{Attempt}. Dispatchers keep polling the DB.", ex.Message, failures);
            }
            finally
            {
                try { channel?.Close(); } catch { /* already closed */ }
                try { channel?.Dispose(); } catch { /* ignore */ }
                try { connection?.Close(TimeSpan.FromSeconds(2)); } catch { /* already closed */ }
                try { connection?.Dispose(); } catch { /* ignore */ }
            }

            // Exponential backoff with jitter: 1s, 2s, 4s ... capped at 60s.
            var delay = TimeSpan.FromSeconds(Math.Min(60, Math.Pow(2, Math.Min(failures, 6))) * (0.8 + Random.Shared.NextDouble() * 0.4));
            try { await Task.Delay(delay, stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }
}
