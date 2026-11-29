namespace NotificationGateway.Application.Abstractions;

/// <summary>
/// Atomic quota counter: "UPDATE ... SET Used = Used + n WHERE Used + n &lt;= Limit". Runs inside the caller's
/// transaction, so a rolled-back request also rolls back the consumption.
/// </summary>
public interface IQuotaCounter
{
    Task<bool> TryConsumeAsync(Guid tenantId, string channelKey, string periodKey, long amount, long limit, CancellationToken cancellationToken);
}
