using System.Globalization;
using NotificationGateway.Domain.Common;

namespace Multi_Tenant_Notification_Gateway.Localization;

/// <summary>
/// English = the catalog template. Arabic = <see cref="ArabicCatalog"/> by code, with enum and nested-message arguments
/// translated too. A code without Arabic falls back to English (a unit test keeps that from happening).
/// </summary>
public sealed class ApiMessageLocalizer : IApiMessageLocalizer
{
    public string Language => ApiLanguage.Current;

    public string Localize(CatalogMessage message, params object?[] arguments)
    {
        if (!ApiLanguage.IsArabic || !ArabicCatalog.Messages.TryGetValue(message.Code, out var arabic))
            return message.Format(arguments);
        return string.Format(CultureInfo.InvariantCulture, arabic, arguments.Select(LocalizeArgument).ToArray());
    }

    public string Localize(ICatalogException exception) => Localize(exception.CatalogMessage, exception.Arguments.ToArray());

    public string TranslateFramework(string? message) =>
        ApiLanguage.IsArabic ? FrameworkMessages.ToArabic(message) : message ?? string.Empty;

    public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> Labels() => EnumLabels.For(ApiLanguage.IsArabic);

    private object? LocalizeArgument(object? argument) => argument switch
    {
        CatalogMessage nested => Localize(nested),
        Enum value when ArabicCatalog.Words.TryGetValue(value, out var word) => word,
        _ => argument
    };
}
