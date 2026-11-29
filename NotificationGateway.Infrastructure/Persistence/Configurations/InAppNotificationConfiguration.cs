using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NotificationGateway.Domain.Notifications;
using NotificationGateway.Domain.Tenants;

namespace NotificationGateway.Infrastructure.Persistence.Configurations;

internal sealed class InAppNotificationConfiguration : IEntityTypeConfiguration<InAppNotification>
{
    public void Configure(EntityTypeBuilder<InAppNotification> b)
    {
        b.ToTable(DbSchema.Tables.InAppNotifications);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.UserId).HasMaxLength(128).IsRequired();
        b.Property(x => x.Title).HasMaxLength(512);
        b.Property(x => x.Body).HasMaxLength(4000);
        b.Property(x => x.NotificationType).HasMaxLength(128);

        b.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);

        // Makes the InApp provider idempotent: a retry can never create a second inbox row.
        b.HasIndex(x => x.DeliveryId).IsUnique();
        b.HasIndex(x => new { x.TenantId, x.UserId, x.IsRead, x.CreatedAt });
    }
}
