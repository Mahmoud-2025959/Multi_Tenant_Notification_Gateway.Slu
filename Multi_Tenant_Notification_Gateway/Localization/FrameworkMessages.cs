using System.Text.RegularExpressions;

namespace Multi_Tenant_Notification_Gateway.Localization;

/// <summary>
/// Arabic for ASP.NET Core's own model-binding and JSON messages. These texts belong to the framework (we do not write
/// them), so they cannot be catalog entries: they are recognised by pattern and the values inside them are kept.
/// Our own messages never come through here.
/// </summary>
public static class FrameworkMessages
{
    /// <summary>What ASP.NET reports when a value cannot be bound and gives no message.</summary>
    public const string EmptyValueInvalid = "The value '' is not valid.";

    private static readonly TimeSpan MatchTimeout = TimeSpan.FromMilliseconds(100);

    private static readonly (Regex Pattern, Func<Match, string> Arabic)[] Patterns =
    {
        (R(@"^The (?<f>.+) field is required\.$"), m => $"الحقل {m.Groups["f"]} مطلوب."),
        (R(@"^The value '(?<v>.*)' is not valid for (?<f>.+)\.$"), m => $"القيمة '{m.Groups["v"]}' غير صالحة للحقل {m.Groups["f"]}."),
        (R(@"^The value '(?<v>.*)' is not valid\.$"), m => $"القيمة '{m.Groups["v"]}' غير صالحة."),
        (R(@"^A non-empty request body is required\.$"), _ => "محتوى الطلب (body) مطلوب."),
        (R(@"^The JSON value could not be converted to (?<t>.+?)\.(?<rest>.*)$"), m => $"قيمة JSON لا يمكن تحويلها للنوع المطلوب ({m.Groups["t"]}).{m.Groups["rest"]}"),
        (R(@"^'(?<c>.)' is an invalid start of a value\.(?<rest>.*)$"), m => $"الـ JSON غير صحيح: الحرف '{m.Groups["c"]}' غير متوقع.{m.Groups["rest"]}"),
        (R(@"^One or more validation errors occurred\.$"), _ => "يوجد خطأ أو أكثر في البيانات المرسلة.")
    };

    public static string ToArabic(string? message)
    {
        if (string.IsNullOrEmpty(message)) return message ?? string.Empty;
        foreach (var (pattern, arabic) in Patterns)
        {
            try
            {
                var match = pattern.Match(message);
                if (match.Success) return arabic(match);
            }
            catch (RegexMatchTimeoutException) { /* never let a translation break the response */ }
        }
        return message;
    }

    private static Regex R(string pattern) => new(pattern, RegexOptions.CultureInvariant | RegexOptions.Compiled, MatchTimeout);
}
