namespace NotificationGateway.Application.Abstractions;

/// <summary>
/// Runs work in ONE database transaction using the configured execution strategy (SQL retry-on-failure),
/// so the whole block is retried as a unit instead of half of it.
/// </summary>
public interface IUnitOfWork
{
    Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> work, CancellationToken cancellationToken);
}
