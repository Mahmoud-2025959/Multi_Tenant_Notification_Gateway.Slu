using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NotificationGateway.Application.Abstractions;
using NotificationGateway.Application.Providers;
using NotificationGateway.Domain.Providers;
using NotificationGateway.Infrastructure.Persistence;

namespace NotificationGateway.Infrastructure.Workers;

/// <summary>Keeps the NotificationProviders catalog in sync with the adapters compiled into this build.</summary>
public sealed class ProviderCatalogSync(IServiceScopeFactory scopes, ILogger<ProviderCatalogSync> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var scope = scopes.CreateScope();
            await SyncAsync(scope.ServiceProvider, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Provider catalog sync failed (database not ready?)");
        }
    }

    public static async Task SyncAsync(IServiceProvider services, CancellationToken ct)
    {
        var registry = services.GetRequiredService<IProviderRegistry>();
        var tenant = services.GetRequiredService<ITenantContext>();
        var db = services.GetRequiredService<NotificationGatewayDbContext>();
        using var tenantScope = tenant.BeginSystemScope();

        var existing = await db.NotificationProviders.ToDictionaryAsync(p => p.Key, StringComparer.OrdinalIgnoreCase, ct);
        foreach (var adapter in registry.All)
        {
            if (existing.TryGetValue(adapter.ProviderName, out var row))
                row.Sync(adapter.Channel, adapter.Descriptor.DisplayName, adapter.Descriptor.Capabilities);
            else
                db.NotificationProviders.Add(new NotificationProvider(adapter.ProviderName, adapter.Channel, adapter.Descriptor.DisplayName, adapter.Descriptor.Capabilities));
        }
        await db.SaveChangesAsync(ct);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
