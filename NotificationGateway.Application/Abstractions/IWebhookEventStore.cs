namespace NotificationGateway.Application.Abstractions;

/// <summary>Replay protection for provider callbacks. Returns false when (providerKey, eventId) was already recorded.</summary>
public interface IWebhookEventStore
{
    Task<bool> TryRecordAsync(string providerKey, string eventId, Guid tenantId, DateTimeOffset receivedAt, CancellationToken cancellationToken);
}
