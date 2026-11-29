using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NotificationGateway.Domain.Notifications;

namespace NotificationGateway.Infrastructure.Persistence.Configurations;

internal sealed class DeliveryAttemptConfiguration : IEntityTypeConfiguration<DeliveryAttempt>
{
    public void Configure(EntityTypeBuilder<DeliveryAttempt> b)
    {
        b.ToTable(DbSchema.Tables.NotificationDeliveryAttempts);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.ProviderKey).HasMaxLength(64);
        b.Property(x => x.Outcome).HasConversion<string>().HasMaxLength(32);
        b.Property(x => x.ProviderMessageId).HasMaxLength(256);
        b.Property(x => x.ErrorCode).HasMaxLength(128);
        b.Property(x => x.ErrorMessage).HasMaxLength(1000);
        b.Property(x => x.CostCurrency).HasMaxLength(3);

        b.HasOne<NotificationDelivery>().WithMany()
            .HasForeignKey(x => new { x.TenantId, x.DeliveryId })
            .HasPrincipalKey(d => new { d.TenantId, d.Id })
            .OnDelete(DeleteBehavior.Cascade);

        b.HasIndex(x => new { x.DeliveryId, x.AttemptNumber }).IsUnique();
        b.HasIndex(x => new { x.TenantId, x.StartedAt }).IncludeProperties(x => new { x.ProviderKey, x.Outcome, x.DurationMs });
    }
}
