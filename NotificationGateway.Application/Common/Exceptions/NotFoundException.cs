namespace NotificationGateway.Application.Common;

/// <summary>
/// 404. Also used when a resource EXISTS but belongs to another tenant, so tenants cannot probe for other tenants' ids.
/// </summary>
public sealed class NotFoundException(string resource, object key) : Exception($"{resource} '{key}' was not found.")
{
    public string Resource { get; } = resource;
}
