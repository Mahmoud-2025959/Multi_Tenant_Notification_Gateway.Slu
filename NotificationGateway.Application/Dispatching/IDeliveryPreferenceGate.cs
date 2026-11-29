using NotificationGateway.Domain.Notifications;
using NotificationGateway.Domain.Tenants;

namespace NotificationGateway.Application.Dispatching;

/// <summary>
/// Applies the recipient's preferences (opt-outs, preferred channels, quiet hours) to a delivery before any provider call.
/// Returns the final result when the delivery is suppressed or deferred, or null when it may be sent now.
/// </summary>
public interface IDeliveryPreferenceGate
{
    Task<ProcessResult?> ApplyAsync(NotificationDelivery delivery, Tenant tenant, DateTimeOffset now, CancellationToken cancellationToken);
}
