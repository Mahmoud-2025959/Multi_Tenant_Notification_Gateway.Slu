namespace NotificationGateway.Domain.Common;

/// <summary>A business rule was violated. The message comes from <see cref="DomainMessages"/>.</summary>
public sealed class DomainException(CatalogMessage message, params object?[] arguments)
    : Exception(message.Format(arguments)), ICatalogException
{
    public string Code => CatalogMessage.Code;

    public CatalogMessage CatalogMessage { get; } = message;

    public IReadOnlyList<object?> Arguments { get; } = arguments;
}
