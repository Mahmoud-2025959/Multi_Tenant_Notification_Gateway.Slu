namespace NotificationGateway.Application.Common;

/// <summary>
/// 404. Also used when a resource EXISTS but belongs to another tenant, so tenants cannot probe for other tenants' ids.
/// </summary>
public sealed class NotFoundException(ResourceType resource, object key)
    : CatalogExceptionBase(AppMessages.NotFound.Resource, new object?[] { resource, key })
{
    public ResourceType Resource { get; } = resource;
}
