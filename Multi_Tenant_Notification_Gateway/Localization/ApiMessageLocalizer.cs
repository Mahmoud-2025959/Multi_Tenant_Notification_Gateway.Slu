namespace Multi_Tenant_Notification_Gateway.Localization;

/// <summary>Default <see cref="IApiMessageLocalizer"/>: the built-in catalog, keyed on the request's UI culture.</summary>
public sealed class ApiMessageLocalizer : IApiMessageLocalizer
{
    public string Language => ApiMessages.Language;

    public string Title(string english) => ApiMessages.Title(english);

    public string Translate(string? message, string? code = null) => ApiMessages.Translate(message, code);

    public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> Labels() => ApiMessages.Labels();
}
