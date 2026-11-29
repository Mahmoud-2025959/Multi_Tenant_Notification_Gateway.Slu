using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Providers;

/// <summary>Resolves adapters by key. Replaces any switch/if-else on provider names.</summary>
public interface IProviderRegistry
{
    bool TryGet(string providerKey, out INotificationProvider provider);
    INotificationProvider Get(string providerKey);
    IReadOnlyCollection<INotificationProvider> All { get; }
    IReadOnlyCollection<INotificationProvider> ForChannel(NotificationChannel channel);
}
