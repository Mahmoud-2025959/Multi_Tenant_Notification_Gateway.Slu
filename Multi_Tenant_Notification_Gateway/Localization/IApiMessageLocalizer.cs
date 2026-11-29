namespace Multi_Tenant_Notification_Gateway.Localization;

/// <summary>
/// Injectable access to the API's Arabic/English messages for the current request (dependency inversion: controllers and
/// handlers depend on this, not on the static catalog). Startup lambdas that run outside DI keep using <see cref="ApiMessages"/>.
/// </summary>
public interface IApiMessageLocalizer
{
    /// <summary>"ar" or "en" for the current request.</summary>
    string Language { get; }

    string Title(string english);

    string Translate(string? message, string? code = null);

    IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> Labels();
}
