namespace NotificationGateway.Application.Abstractions;

/// <summary>Wakes local dispatchers right after new work is committed (in addition to RabbitMQ and polling).</summary>
public interface IDispatchSignal
{
    void Notify();
}
