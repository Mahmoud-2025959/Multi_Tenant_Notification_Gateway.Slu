using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NotificationGateway.Domain.Notifications;

namespace NotificationGateway.Infrastructure.Persistence.Configurations;

internal sealed class NotificationDeliveryConfiguration : IEntityTypeConfiguration<NotificationDelivery>
{
    public void Configure(EntityTypeBuilder<NotificationDelivery> b)
    {
        b.ToTable(DbSchema.Tables.NotificationDeliveries);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.HasAlternateKey(x => new { x.TenantId, x.Id });

        b.Property(x => x.Channel).HasConversion<string>().HasMaxLength(16);
        b.Property(x => x.Priority).HasConversion<int>();
        b.Property(x => x.Status).HasConversion<int>();   // int: used by the leasing SQL and indexes
        b.Property(x => x.Language).HasConversion<string>().HasMaxLength(8);
        b.Property(x => x.LockedBy).HasMaxLength(128);
        b.Property(x => x.LastProviderKey).HasMaxLength(64);
        b.Property(x => x.ProviderMessageId).HasMaxLength(256);
        b.Property(x => x.LastError).HasMaxLength(1000);
        b.Property(x => x.Address).HasMaxLength(512);
        b.Property(x => x.Subject).HasMaxLength(512);
        b.Property(x => x.Body).HasColumnType(DbSchema.MaxText);
        b.Property(x => x.RowVersion).IsRowVersion();
        b.Ignore(x => x.IsTerminal);
        b.Ignore(x => x.AttemptsExhausted);
        b.Ignore(x => x.ProviderIdempotencyKey);

        // Restrict (NO ACTION): Notification -> Recipients and Notification -> Deliveries already cascade;
        // SQL Server rejects multiple cascade paths.
        b.HasOne(x => x.Recipient).WithMany()
            .HasForeignKey(x => new { x.TenantId, x.RecipientId })
            .HasPrincipalKey(r => new { r.TenantId, r.Id })
            .OnDelete(DeleteBehavior.Restrict);

        // One delivery per recipient per channel: the second line of defence against duplicate fan-out.
        b.HasIndex(x => new { x.NotificationId, x.RecipientId, x.Channel }).IsUnique();

        // Dispatcher: "due work" scan.
        b.HasIndex(x => new { x.Status, x.NextAttemptAt })
            .IncludeProperties(x => new { x.TenantId, x.Priority })
            .HasDatabaseName(DbSchema.Indexes.DeliveriesDue);

        // Recovery: expired leases.
        b.HasIndex(x => new { x.Status, x.LockedUntil }).HasDatabaseName(DbSchema.Indexes.DeliveriesLease);

        // Webhooks: match a provider callback to a delivery of the owning configuration.
        b.HasIndex(x => new { x.LastProviderConfigurationId, x.ProviderMessageId })
            .HasFilter(DbSchema.Filters.ProviderMessageIdNotNull)
            .HasDatabaseName(DbSchema.Indexes.DeliveriesProviderMessage);

        // Reports.
        b.HasIndex(x => new { x.TenantId, x.CreatedAt }).IncludeProperties(x => new { x.Channel, x.Status, x.LastProviderKey });
    }
}
