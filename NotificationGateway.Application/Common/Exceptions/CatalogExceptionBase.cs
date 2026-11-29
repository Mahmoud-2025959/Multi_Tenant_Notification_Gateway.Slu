using NotificationGateway.Domain.Common;

namespace NotificationGateway.Application.Common;

/// <summary>Base for application exceptions whose message comes from <see cref="AppMessages"/>.</summary>
public abstract class CatalogExceptionBase(CatalogMessage message, object?[] arguments)
    : Exception(message.Format(arguments)), ICatalogException
{
    public CatalogMessage CatalogMessage { get; } = message;

    public IReadOnlyList<object?> Arguments { get; } = arguments;

    /// <summary>Stable error code (the catalog code).</summary>
    public string Code => CatalogMessage.Code;
}
