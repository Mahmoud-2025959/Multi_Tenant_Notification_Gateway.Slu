namespace NotificationGateway.Domain.Common;

/// <summary>
/// Marks an entity that is either owned by a tenant (TenantId != null) or shared/system-wide (TenantId == null).
/// Tenants can READ shared rows but only system administrators can create/modify them.
/// Used for provider configurations and templates ("Support both shared and tenant-specific ... where appropriate").
/// </summary>
public interface IOptionallyTenantOwned
{
    Guid? TenantId { get; }
}
