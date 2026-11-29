using NotificationGateway.Domain.Common;

namespace NotificationGateway.Application.Abstractions;

/// <summary>Renders a catalog message in the current caller's language (Arabic or English). Implemented by the API host.</summary>
public interface IMessageLocalizer
{
    string Localize(CatalogMessage message, params object?[] arguments);
}
