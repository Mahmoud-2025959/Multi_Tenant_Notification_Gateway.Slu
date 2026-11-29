using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NotificationGateway.Application.Abstractions;
using NotificationGateway.Application.Providers;
using NotificationGateway.Domain.Enums;
using NotificationGateway.Domain.Notifications;
using NotificationGateway.Infrastructure.Persistence;

namespace NotificationGateway.Infrastructure.Providers;

/// <summary>
/// In-app inbox. Writing the row IS the delivery (SynchronousDelivery). Idempotent: the unique index on DeliveryId
/// means a retry after a crash finds the existing row and reports success instead of creating a duplicate.
/// </summary>
public sealed class InAppProvider(IServiceScopeFactory scopes, TimeProvider clock) : ProviderBase
{
    public const string Key = "inapp";
    public const string DisplayName = "In-app inbox";
    public override string ProviderName => Key;
    public override NotificationChannel Channel => NotificationChannel.InApp;
    public override ProviderDescriptor Descriptor { get; } = new(DisplayName,
        ProviderCapabilities.SynchronousDelivery | ProviderCapabilities.IdempotencyKey, Array.Empty<string>(), Array.Empty<string>());

    public override async Task<NotificationResult> SendAsync(NotificationMessage message, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(message.RecipientUserId))
            return NotificationResult.RecipientRejected(ProviderMessages.NoUser, null, NotificationChannel.InApp);

        // Own scope + own DbContext: the adapter is a singleton and must not share the dispatcher's unit of work.
        using var scope = scopes.CreateScope();
        var tenant = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        var db = scope.ServiceProvider.GetRequiredService<NotificationGatewayDbContext>();
        using var tenantScope = tenant.BeginScope(message.TenantId);

        var existing = await db.InAppNotifications.AsNoTracking().FirstOrDefaultAsync(n => n.DeliveryId == message.DeliveryId, ct);
        if (existing is not null) return NotificationResult.Accepted(existing.Id.ToString());

        var row = new InAppNotification(message.TenantId, message.RecipientUserId, message.DeliveryId, message.Subject, message.Body,
            message.NotificationType, clock.GetUtcNow());
        db.InAppNotifications.Add(row);
        try
        {
            await db.SaveChangesAsync(ct);
            return NotificationResult.Accepted(row.Id.ToString());
        }
        catch (DbUpdateException)
        {
            // Lost a race with a concurrent retry of the same delivery: the row exists, so it is delivered.
            var winner = await db.InAppNotifications.AsNoTracking().FirstOrDefaultAsync(n => n.DeliveryId == message.DeliveryId, ct);
            return winner is not null
                ? NotificationResult.Accepted(winner.Id.ToString())
                : NotificationResult.Transient(ProviderMessages.InAppStoreFailed);
        }
    }
}
