using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Billing;

/// <summary>Default rule: one unit per message (e-mail, WhatsApp, push, voice, in-app, SignalR).</summary>
public sealed class PerMessagePolicy : IBillableUnitsPolicy
{
    public bool AppliesTo(NotificationChannel channel) => true;

    public int UnitsFor(string? body) => 1;
}
