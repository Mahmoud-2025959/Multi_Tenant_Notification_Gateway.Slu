using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Security;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace NotificationGateway.Infrastructure.Providers;

/// <summary>GSM 03.38 vs UCS-2 segment calculation (160/153 vs 70/67 characters), ported from the Attendance System.</summary>
public static class SmsEncoding
{
    private const string Gsm7 = "@£$¥èéùìòÇ\nØø\rÅåΔ_ΦΓΛΩΠΨΣΘΞÆæßÉ !\"#¤%&'()*+,-./0123456789:;<=>?¡ABCDEFGHIJKLMNOPQRSTUVWXYZÄÖÑÜ§¿abcdefghijklmnopqrstuvwxyzäöñüà";
    private const string Gsm7Extended = "^{}\\[~]|€";

    public static bool RequiresUnicode(string text) => text.Any(c => !Gsm7.Contains(c) && !Gsm7Extended.Contains(c));

    public static int Segments(string text)
    {
        if (string.IsNullOrEmpty(text)) return 1;
        if (RequiresUnicode(text)) return text.Length <= 70 ? 1 : (int)Math.Ceiling(text.Length / 67.0);
        var length = text.Sum(c => Gsm7Extended.Contains(c) ? 2 : 1);
        return length <= 160 ? 1 : (int)Math.Ceiling(length / 153.0);
    }
}
