using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Billing;

/// <summary>
/// Pure billing rules shared by the <see cref="IBillableUnitsPolicy"/> implementations. SMS is billed per SEGMENT, and
/// Arabic text (UCS-2) fits far fewer characters per segment than Latin text (GSM-7), so the same "1 message" can cost
/// 1x or 3x. In-app and SignalR are internal and cost nothing.
/// </summary>
public static class BillableUnits
{
    // GSM 03.38 basic character set and the extension table (extension characters take two septets).
    private const string Gsm7Basic =
        "@£$¥èéùìòÇ\nØø\rÅåΔ_ΦΓΛΩΠΨΣΘΞÆæßÉ !\"#¤%&'()*+,-./0123456789:;<=>?¡ABCDEFGHIJKLMNOPQRSTUVWXYZÄÖÑÜ§¿abcdefghijklmnopqrstuvwxyzäöñüà";
    private const string Gsm7Extension = "^{}\\[~]|€\f";

    public static bool IsInternal(NotificationChannel channel) => channel is NotificationChannel.InApp or NotificationChannel.SignalR;

    /// <summary>GSM-7: 160 chars in one segment, 153 per segment when split. UCS-2 (e.g. Arabic): 70, then 67.</summary>
    public static int SmsSegments(string? body)
    {
        if (string.IsNullOrEmpty(body)) return 1;

        var septets = 0;
        var gsm = true;
        foreach (var c in body)
        {
            if (Gsm7Basic.Contains(c)) septets += 1;
            else if (Gsm7Extension.Contains(c)) septets += 2;
            else { gsm = false; break; }
        }

        if (gsm) return septets <= 160 ? 1 : (int)Math.Ceiling(septets / 153.0);
        var units = body.Length;   // UTF-16 code units = UCS-2 characters as counted by carriers
        return units <= 70 ? 1 : (int)Math.Ceiling(units / 67.0);
    }
}
