using NotificationGateway.Domain.Notifications;
using NotificationGateway.Domain.Providers;

namespace NotificationGateway.Application.Billing;

/// <summary>Freezes what a provider call costs on the attempt row (price snapshot).</summary>
public interface IAttemptCostRecorder
{
    Task RecordAsync(DeliveryAttempt attempt, NotificationDelivery delivery, TenantProviderConfiguration configuration, CancellationToken cancellationToken);
}
