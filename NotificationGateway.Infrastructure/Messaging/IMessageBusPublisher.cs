using System.Text;
using System.Threading.Channels;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace NotificationGateway.Infrastructure.Messaging;

public interface IMessageBusPublisher
{
    /// <summary>False when the broker is switched off in configuration (wake-ups are then local + DB polling only).</summary>
    bool IsEnabled { get; }

    /// <summary>Returns false when the broker is unavailable (the outbox keeps the message and retries).</summary>
    bool TryPublish(string routingKey, string payload);
}
