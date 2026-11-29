using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Billing;

/// <summary>
/// How one channel counts billable units for a message. A new billing rule (e.g. voice per minute) is a new
/// implementation registered in DI; <see cref="BillableUnitsCalculator"/> does not change (open/closed).
/// </summary>
public interface IBillableUnitsPolicy
{
    bool AppliesTo(NotificationChannel channel);

    int UnitsFor(string? body);
}
