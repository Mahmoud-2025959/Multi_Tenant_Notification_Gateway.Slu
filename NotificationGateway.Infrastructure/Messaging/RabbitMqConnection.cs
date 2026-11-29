using System.Text;
using System.Threading.Channels;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace NotificationGateway.Infrastructure.Messaging;

/// <summary>
/// RabbitMQ is used as a WAKE-UP signal, not as the source of truth: the DB delivery row is. So a lost message only
/// delays work until the next DB poll, and a duplicated message is harmless (the SQL lease admits one dispatcher).
/// This class owns the PUBLISHING connection (auto-recovering); the consumer opens its own connection.
/// </summary>
public sealed class RabbitMqConnection(IOptions<RabbitMqOptions> options, ILogger<RabbitMqConnection> logger) : IMessageBusPublisher, IDisposable
{
    private readonly object _sync = new();
    private IConnection? _connection;
    private IModel? _publishChannel;
    private DateTimeOffset _nextConnectAttempt = DateTimeOffset.MinValue;

    public RabbitMqOptions Options => options.Value;
    public bool IsEnabled => Options.Enabled;

    /// <summary>Opens a connection and declares the exchange. Throws when the broker is unreachable.</summary>
    public IConnection CreateConnection(string clientName, bool automaticRecovery)
    {
        var factory = new ConnectionFactory
        {
            Uri = new Uri(Options.Uri),
            DispatchConsumersAsync = true,
            AutomaticRecoveryEnabled = automaticRecovery,
            TopologyRecoveryEnabled = automaticRecovery,
            RequestedConnectionTimeout = TimeSpan.FromSeconds(5),
            RequestedHeartbeat = TimeSpan.FromSeconds(30),
            ClientProvidedName = clientName
        };
        var connection = factory.CreateConnection();
        using var setup = connection.CreateModel();
        setup.ExchangeDeclare(Options.Exchange, ExchangeType.Topic, durable: true);
        return connection;
    }

    private IConnection? GetPublishConnection()
    {
        if (!Options.Enabled) return null;
        if (_connection is { IsOpen: true }) return _connection;
        if (DateTimeOffset.UtcNow < _nextConnectAttempt) return null;   // recently failed: do not block the relay again
        try
        {
            _connection?.Dispose();
            _connection = CreateConnection(RabbitMqOptions.PublisherConnectionName, automaticRecovery: true);
            return _connection;
        }
        catch (Exception ex)
        {
            _nextConnectAttempt = DateTimeOffset.UtcNow.AddSeconds(Options.ReconnectDelaySeconds);
            logger.LogWarning("RabbitMQ unavailable ({Message}); dispatchers fall back to DB polling. Next try in {Seconds}s.",
                ex.Message, Options.ReconnectDelaySeconds);
            _connection = null;
            return null;
        }
    }

    public bool TryPublish(string routingKey, string payload)
    {
        lock (_sync)
        {
            var connection = GetPublishConnection();
            if (connection is null) return false;
            try
            {
                if (_publishChannel is not { IsOpen: true })
                {
                    _publishChannel?.Dispose();
                    _publishChannel = connection.CreateModel();
                    _publishChannel.ConfirmSelect();
                }
                var props = _publishChannel.CreateBasicProperties();
                props.Persistent = false;   // a wake-up has no value after a broker restart: the DB poll covers it
                props.ContentType = System.Net.Mime.MediaTypeNames.Application.Json;
                _publishChannel.BasicPublish(Options.Exchange, routingKey, props, Encoding.UTF8.GetBytes(payload));
                _publishChannel.WaitForConfirmsOrDie(TimeSpan.FromSeconds(5));
                return true;
            }
            catch (Exception ex)
            {
                logger.LogWarning("RabbitMQ publish failed: {Message}", ex.Message);
                try { _publishChannel?.Dispose(); } catch { /* ignore */ }
                _publishChannel = null;
                return false;
            }
        }
    }

    public void Dispose()
    {
        lock (_sync)
        {
            try { _publishChannel?.Close(); } catch { /* ignore */ }
            try { _connection?.Close(); } catch { /* ignore */ }
        }
    }
}
