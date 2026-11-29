using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NotificationGateway.Domain.Notifications;
using NotificationGateway.Domain.Tenants;

namespace NotificationGateway.Infrastructure.Persistence.Configurations;

internal sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> b)
    {
        b.ToTable(DbSchema.Tables.Notifications);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();

        // Alternate key used as the principal of composite (TenantId, NotificationId) foreign keys.
        b.HasAlternateKey(x => new { x.TenantId, x.Id });

        b.Property(x => x.IdempotencyKey).HasMaxLength(128);
        b.Property(x => x.RequestHash).HasMaxLength(64);
        b.Property(x => x.NotificationType).HasMaxLength(128).IsRequired();
        b.Property(x => x.TemplateCode).HasMaxLength(128).IsRequired();
        b.Property(x => x.Priority).HasConversion<int>();
        b.Property(x => x.DataJson).HasColumnType(DbSchema.MaxText);
        b.Property(x => x.CorrelationId).HasMaxLength(128);
        b.Property(x => x.RequestedBy).HasMaxLength(128);

        b.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);

        b.HasMany(x => x.Recipients).WithOne()
            .HasForeignKey(r => new { r.TenantId, r.NotificationId })
            .HasPrincipalKey(n => new { n.TenantId, n.Id })
            .OnDelete(DeleteBehavior.Cascade);

        b.HasMany(x => x.Deliveries).WithOne(d => d.Notification)
            .HasForeignKey(d => new { d.TenantId, d.NotificationId })
            .HasPrincipalKey(n => new { n.TenantId, n.Id })
            .OnDelete(DeleteBehavior.Cascade);

        b.Navigation(x => x.Recipients).UsePropertyAccessMode(PropertyAccessMode.Field);
        b.Navigation(x => x.Deliveries).UsePropertyAccessMode(PropertyAccessMode.Field);

        // Idempotency (T11): one key per tenant. Filtered so requests without a key are not constrained.
        b.HasIndex(x => new { x.TenantId, x.IdempotencyKey }).IsUnique().HasFilter(DbSchema.Filters.IdempotencyKeyNotNull);
        b.HasIndex(x => new { x.TenantId, x.CreatedAt });
        b.HasIndex(x => new { x.TenantId, x.NotificationType, x.CreatedAt });
    }
}
