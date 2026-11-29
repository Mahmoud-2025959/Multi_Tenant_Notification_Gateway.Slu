using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Billing;

/// <summary>
/// Calculates billable SMS segments and identifies internal notification channels.
///
/// GSM-7:
/// - Single segment: 160 septets.
/// - Concatenated segments: 153 septets.
///
/// Unicode (commonly referred to as UCS-2 by SMS providers):
/// - Single segment: 70 UTF-16 code units.
/// - Concatenated segments: 67 UTF-16 code units.
///
/// InApp and SignalR are internal channels and are not billed.
/// </summary>
public static class BillableUnits
{
    private const int Gsm7SingleSegmentLimit = 160;
    private const int Gsm7ConcatenatedSegmentLimit = 153;

    private const int UnicodeSingleSegmentLimit = 70;
    private const int UnicodeConcatenatedSegmentLimit = 67;

    // GSM 03.38 default alphabet.
    // Each character consumes one septet.
    private const string Gsm7Basic =
        "@£$¥èéùìòÇ\nØø\rÅåΔ_ΦΓΛΩΠΨΣΘΞÆæßÉ !\"#¤%&'()*+,-./0123456789:;<=>?¡ABCDEFGHIJKLMNOPQRSTUVWXYZÄÖÑÜ§¿abcdefghijklmnopqrstuvwxyzäöñüà";

    // GSM 03.38 extension table.
    // Each character consumes two septets.
    private const string Gsm7Extension =
        "^{}\\[~]|€\f";

    public static bool IsInternal(NotificationChannel channel) =>
        channel is NotificationChannel.InApp
            or NotificationChannel.SignalR;

    /// <summary>
    /// Calculates the number of SMS segments required to send a message.
    /// Empty messages consume zero billable segments.
    /// </summary>
    public static int SmsSegments(string? body)
    {
        if (string.IsNullOrEmpty(body))
            return 0;

        return IsGsm7(body)
            ? CalculateGsm7Segments(body)
            : CalculateUnicodeSegments(body);
    }

    /// <summary>
    /// Determines whether every UTF-16 character belongs to GSM-7.
    /// </summary>
    private static bool IsGsm7(string body)
    {
        foreach (var character in body)
        {
            if (!Gsm7Basic.Contains(character) &&
                !Gsm7Extension.Contains(character))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Calculates GSM-7 segments using septet counts.
    /// Extension-table characters consume two septets.
    /// </summary>
    private static int CalculateGsm7Segments(string body)
    {
        long septets = 0;

        foreach (var character in body)
        {
            septets += Gsm7Extension.Contains(character) ? 2 : 1;
        }

        return CalculateSegments(
            septets,
            Gsm7SingleSegmentLimit,
            Gsm7ConcatenatedSegmentLimit);
    }

    /// <summary>
    /// Calculates Unicode segments using UTF-16 code units.
    /// Supplementary Unicode characters, such as many emojis,
    /// consume two UTF-16 code units.
    /// </summary>
    private static int CalculateUnicodeSegments(string body)
    {
        var units = (long)body.Length;

        return CalculateSegments(
            units,
            UnicodeSingleSegmentLimit,
            UnicodeConcatenatedSegmentLimit);
    }

    /// <summary>
    /// Calculates the number of required segments without floating-point math.
    /// </summary>
    private static int CalculateSegments(
        long units,
        int singleSegmentLimit,
        int concatenatedSegmentLimit)
    {
        if (units <= 0)
            return 0;

        if (units <= singleSegmentLimit)
            return 1;

        return checked(
            (int)(1 + (units - 1) / concatenatedSegmentLimit));
    }
}
