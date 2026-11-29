using NotificationGateway.Application.Abstractions;
using NotificationGateway.Domain.Common;

namespace Multi_Tenant_Notification_Gateway.Localization;

/// <summary>
/// Catalog messages in the current request's language (dependency inversion: controllers, handlers and the application
/// layer depend on this, not on the Arabic catalog).
/// </summary>
public interface IApiMessageLocalizer : IMessageLocalizer
{
    /// <summary>"ar" or "en" for the current request.</summary>
    string Language { get; }

    /// <summary>The message of an exception that came from the catalog.</summary>
    string Localize(ICatalogException exception);

    /// <summary>ASP.NET Core's own model-binding messages (not ours, so they are matched by pattern).</summary>
    string TranslateFramework(string? message);

    IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> Labels();
}
