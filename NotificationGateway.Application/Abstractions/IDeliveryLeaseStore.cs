namespace NotificationGateway.Application.Abstractions;

/// <summary>
/// SQL-level leasing of due deliveries (UPDLOCK + READPAST). Two dispatchers can never lease the same row (T16).
/// Leased rows are already in status Processing with LockedBy = workerId when this returns.
/// </summary>
public interface IDeliveryLeaseStore
{
    Task<IReadOnlyList<Guid>> LeaseDueAsync(string workerId, int batchSize, TimeSpan lease, CancellationToken cancellationToken);
    Task<IReadOnlyList<Guid>> FindExpiredLeasesAsync(int batchSize, CancellationToken cancellationToken);
}
