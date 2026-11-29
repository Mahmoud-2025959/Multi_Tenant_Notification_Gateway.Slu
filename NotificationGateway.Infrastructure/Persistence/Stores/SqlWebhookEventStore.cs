using System.Data;
using System.Data.Common;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using NotificationGateway.Application.Abstractions;

namespace NotificationGateway.Infrastructure.Persistence;

/// <summary>Insert-once with the unique index (ProviderKey, EventId) as the arbiter (also safe across instances).</summary>
internal sealed class SqlWebhookEventStore(NotificationGatewayDbContext db) : IWebhookEventStore
{
    private const string Sql = """
        INSERT INTO [ProcessedWebhookEvents] ([ProviderKey], [EventId], [TenantId], [ReceivedAt])
        SELECT @provider, @event, @tenant, @at
        WHERE NOT EXISTS (SELECT 1 FROM [ProcessedWebhookEvents] WHERE [ProviderKey] = @provider AND [EventId] = @event);
        """;

    public async Task<bool> TryRecordAsync(string providerKey, string eventId, Guid tenantId, DateTimeOffset receivedAt, CancellationToken ct)
    {
        try
        {
            var rows = await db.Database.ExecuteSqlRawAsync(Sql, new object[]
            {
                new SqlParameter("@provider", providerKey),
                new SqlParameter("@event", eventId.Length > 256 ? eventId[..256] : eventId),
                new SqlParameter("@tenant", tenantId),
                new SqlParameter("@at", receivedAt)
            }, ct);
            return rows == 1;
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            return false;   // lost a race with an identical concurrent callback
        }
    }
}
