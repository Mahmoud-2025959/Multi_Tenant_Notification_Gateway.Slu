using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Billing;

public interface IBillableUnitsCalculator
{
    int For(NotificationChannel channel, string? body);
}
