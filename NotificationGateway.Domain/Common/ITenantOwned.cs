namespace NotificationGateway.Domain.Common;

/// <summary>
/// Marks an entity that ALWAYS belongs to exactly one tenant.
/// Persistence applies a global query filter on TenantId for every type implementing this,
/// and the SaveChanges interceptor refuses to persist one whose TenantId differs from the current tenant.
/// </summary>
public interface ITenantOwned
{
    Guid TenantId { get; }
}
