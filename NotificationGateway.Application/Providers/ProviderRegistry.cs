using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Providers;

internal sealed class ProviderRegistry : IProviderRegistry
{
    private readonly IReadOnlyDictionary<string, INotificationProvider> _providers;

    public ProviderRegistry(IEnumerable<INotificationProvider> providers)
    {
        var dict = new Dictionary<string, INotificationProvider>(StringComparer.OrdinalIgnoreCase);
        foreach (var provider in providers)
        {
            if (!dict.TryAdd(provider.ProviderName, provider))
                throw new InvalidOperationException(AppMessages.Providers.RegisteredTwice.Format(provider.ProviderName));
        }
        _providers = dict;
    }

    public IReadOnlyCollection<INotificationProvider> All => _providers.Values.ToList();

    public bool TryGet(string providerKey, out INotificationProvider provider) =>
        _providers.TryGetValue(providerKey, out provider!);

    public INotificationProvider Get(string providerKey) =>
        TryGet(providerKey, out var p) ? p : throw new KeyNotFoundException(AppMessages.Providers.NoAdapter.Format(providerKey));

    public IReadOnlyCollection<INotificationProvider> ForChannel(NotificationChannel channel) =>
        _providers.Values.Where(p => p.Channel == channel).ToList();
}
