using System.Data;
using System.Data.Common;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using NotificationGateway.Application.Abstractions;

namespace NotificationGateway.Infrastructure.Persistence;

/// <summary>
/// Leasing with UPDLOCK + READPAST: each dispatcher instance atomically claims rows nobody else holds, skipping locked
/// rows instead of waiting. Highest priority first, then oldest due. Works across any number of API/worker instances.
/// </summary>
internal sealed class SqlDeliveryLeaseStore(NotificationGatewayDbContext db, TimeProvider clock) : IDeliveryLeaseStore
{
    private const string LeaseSql = """
        WITH due AS (
            SELECT TOP (@batch) *
            FROM [NotificationDeliveries] WITH (UPDLOCK, READPAST, ROWLOCK)
            WHERE [Status] IN (1, 6) AND [NextAttemptAt] <= @now
            ORDER BY [Priority] DESC, [NextAttemptAt]
        )
        UPDATE due
        SET [Status] = 2, [LockedBy] = @worker, [LockedUntil] = @until, [UpdatedAt] = @now
        OUTPUT inserted.[Id];
        """;

    private const string ExpiredSql = """
        SELECT TOP (@batch) [Id]
        FROM [NotificationDeliveries] WITH (READPAST)
        WHERE [Status] = 2 AND [LockedUntil] < @now
        ORDER BY [LockedUntil];
        """;

    public async Task<IReadOnlyList<Guid>> LeaseDueAsync(string workerId, int batchSize, TimeSpan lease, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        return await QueryIdsAsync(LeaseSql, ct,
            ("@batch", batchSize), ("@now", now), ("@worker", workerId), ("@until", now.Add(lease)));
    }

    public async Task<IReadOnlyList<Guid>> FindExpiredLeasesAsync(int batchSize, CancellationToken ct) =>
        await QueryIdsAsync(ExpiredSql, ct, ("@batch", batchSize), ("@now", clock.GetUtcNow()));

    private async Task<List<Guid>> QueryIdsAsync(string sql, CancellationToken ct, params (string Name, object Value)[] parameters)
    {
        var connection = db.Database.GetDbConnection();
        var opened = connection.State != ConnectionState.Open;
        if (opened) await connection.OpenAsync(ct);
        try
        {
            await using DbCommand command = connection.CreateCommand();
            command.CommandText = sql;
            command.Transaction = db.Database.CurrentTransaction?.GetDbTransaction();
            foreach (var (name, value) in parameters)
            {
                var p = command.CreateParameter();
                p.ParameterName = name;
                p.Value = value;
                command.Parameters.Add(p);
            }

            var ids = new List<Guid>();
            await using var reader = await command.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct)) ids.Add(reader.GetGuid(0));
            return ids;
        }
        finally
        {
            if (opened) await connection.CloseAsync();
        }
    }
}
