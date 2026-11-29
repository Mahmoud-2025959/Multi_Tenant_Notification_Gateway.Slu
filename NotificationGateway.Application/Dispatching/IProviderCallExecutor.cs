using NotificationGateway.Application.Providers;
using NotificationGateway.Domain.Notifications;
using NotificationGateway.Domain.Providers;

namespace NotificationGateway.Application.Dispatching;

/// <summary>Calls one provider adapter for one delivery and turns every way that can end into a <see cref="NotificationResult"/>.</summary>
public interface IProviderCallExecutor
{
    Task<NotificationResult> ExecuteAsync(INotificationProvider adapter, NotificationDelivery delivery, TenantProviderConfiguration configuration,
        int timeoutSeconds, CancellationToken cancellationToken);
}
