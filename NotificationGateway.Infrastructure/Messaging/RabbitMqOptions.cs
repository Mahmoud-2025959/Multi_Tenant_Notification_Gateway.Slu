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
    public bool Enabled { get; set; } = true;
    public string Uri { get; set; } = "amqp://guest:guest@localhost:5672/";
    public string Exchange { get; set; } = "notification-gateway";

    /// <summary>Prefix of the per-instance wake-up queue: "{WakeupQueue}.{machine}.{random}".</summary>
    public string WakeupQueue { get; set; } = "ng.dispatch.wakeup";

    /// <summary>After a failed connect, do not try again for this long (keeps the outbox relay from blocking on every message).</summary>
    public int ReconnectDelaySeconds { get; set; } = 15;
}
