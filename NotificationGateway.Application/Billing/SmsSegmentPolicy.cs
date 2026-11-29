using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Billing;

/// <summary>SMS: one unit per segment (GSM-7 160/153, UCS-2 70/67).</summary>
public sealed class SmsSegmentPolicy : IBillableUnitsPolicy
{
    public bool AppliesTo(NotificationChannel channel) => channel == NotificationChannel.Sms;

    public int UnitsFor(string? body) => BillableUnits.SmsSegments(body);
}
