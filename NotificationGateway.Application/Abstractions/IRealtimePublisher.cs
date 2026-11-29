namespace NotificationGateway.Application.Abstractions;

/// <summary>Real-time push to connected clients (implemented with SignalR in the API host).</summary>
public interface IRealtimePublisher
{
    Task PublishToUserAsync(Guid tenantId, string userId, RealtimeMessage message, CancellationToken cancellationToken);
}
