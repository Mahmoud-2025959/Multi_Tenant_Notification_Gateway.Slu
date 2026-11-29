namespace NotificationGateway.Domain.Common;

/// <summary>An exception whose message comes from the catalog, so the API can return it in the caller's language.</summary>
public interface ICatalogException
{
    CatalogMessage CatalogMessage { get; }

    IReadOnlyList<object?> Arguments { get; }
}
