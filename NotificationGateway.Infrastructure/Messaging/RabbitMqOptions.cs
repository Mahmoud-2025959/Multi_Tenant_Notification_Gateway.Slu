using System.Text;
using System.Threading.Channels;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace NotificationGateway.Infrastructure.Messaging;

public sealed class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";
    public const string DefaultUri = "amqp://guest:guest@localhost:5672/";
    public const string DefaultExchange = "notification-gateway";
    public const string DefaultWakeupQueue = "ng.dispatch.wakeup";

    /// <summary>Binding of the wake-up queue: every outbox type starting with "deliveries." (see OutboxTypeDeliveriesQueued).</summary>
    public const string WakeupBindingKey = "deliveries.#";

    /// <summary>Connection names shown in the RabbitMQ management UI.</summary>
    public const string PublisherConnectionName = "notification-gateway-publisher";
    public const string ConsumerConnectionPrefix = "notification-gateway-consumer-";

    /// <summary>Queue arguments.</summary>
    public const string MaxLengthArgument = "x-max-length";
    public const string OverflowArgument = "x-overflow";
    public const string DropHeadOverflow = "drop-head";

    public bool Enabled { get; set; } = true;
    public string Uri { get; set; } = DefaultUri;
    public string Exchange { get; set; } = DefaultExchange;

    /// <summary>Prefix of the per-instance wake-up queue: "{WakeupQueue}.{machine}.{random}".</summary>
    public string WakeupQueue { get; set; } = DefaultWakeupQueue;

    /// <summary>After a failed connect, do not try again for this long (keeps the outbox relay from blocking on every message).</summary>
    public int ReconnectDelaySeconds { get; set; } = 15;
}
