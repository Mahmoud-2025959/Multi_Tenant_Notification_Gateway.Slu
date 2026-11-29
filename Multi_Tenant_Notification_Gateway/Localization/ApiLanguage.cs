using System.Globalization;

namespace Multi_Tenant_Notification_Gateway.Localization;

/// <summary>Languages of API messages and how the current request's language is read.</summary>
public static class ApiLanguage
{
    public const string Arabic = "ar";
    public const string English = "en";

    /// <summary>Query-string key: <c>?lang=ar</c>.</summary>
    public const string QueryKey = "lang";

    public static bool IsArabic => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == Arabic;

    public static string Current => IsArabic ? Arabic : English;
}
