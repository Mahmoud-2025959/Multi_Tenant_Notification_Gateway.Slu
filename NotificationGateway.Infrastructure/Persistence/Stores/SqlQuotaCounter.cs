using System.Data;
using System.Data.Common;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using NotificationGateway.Application.Abstractions;

namespace NotificationGateway.Infrastructure.Persistence;

/// <summary>
/// Concurrency-safe quota counter. The conditional UPDATE is atomic in SQL Server, so two API instances racing for the
/// last unit cannot both succeed. Runs in the caller's transaction (rolled back with the request).
/// </summary>
internal sealed class SqlQuotaCounter(NotificationGatewayDbContext db) : IQuotaCounter
{
    private const string Sql = """
        SET NOCOUNT ON;
        IF NOT EXISTS (SELECT 1 FROM [NotificationQuotaUsages] WITH (UPDLOCK, HOLDLOCK)
                       WHERE [TenantId] = @tenant AND [ChannelKey] = @channel AND [PeriodKey] = @period)
            INSERT INTO [NotificationQuotaUsages] ([TenantId], [ChannelKey], [PeriodKey], [Used]) VALUES (@tenant, @channel, @period, 0);
        SET NOCOUNT OFF;
        UPDATE [NotificationQuotaUsages]
        SET [Used] = [Used] + @amount
        WHERE [TenantId] = @tenant AND [ChannelKey] = @channel AND [PeriodKey] = @period AND [Used] + @amount <= @limit;
        """;

    public async Task<bool> TryConsumeAsync(Guid tenantId, string channelKey, string periodKey, long amount, long limit, CancellationToken ct)
    {
        var affected = await db.Database.ExecuteSqlRawAsync(Sql, new object[]
        {
            new SqlParameter("@tenant", tenantId),
            new SqlParameter("@channel", channelKey),
            new SqlParameter("@period", periodKey),
            new SqlParameter("@amount", amount),
            new SqlParameter("@limit", limit)
        }, ct);
        return affected == 1;
    }
}
