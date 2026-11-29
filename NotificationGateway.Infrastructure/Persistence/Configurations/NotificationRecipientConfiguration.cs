using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NotificationGateway.Domain.Notifications;

namespace NotificationGateway.Infrastructure.Persistence.Configurations;

internal sealed class NotificationRecipientConfiguration : IEntityTypeConfiguration<NotificationRecipient>
{
    public void Configure(EntityTypeBuilder<NotificationRecipient> b)
    {
        b.ToTable(DbSchema.Tables.NotificationRecipients);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.HasAlternateKey(x => new { x.TenantId, x.Id });

        b.Property(x => x.UserId).HasMaxLength(128);
        b.Property(x => x.Email).HasMaxLength(320);
        b.Property(x => x.Phone).HasMaxLength(32);
        b.Property(x => x.DeviceToken).HasMaxLength(512);
        b.Property(x => x.Language).HasConversion<string>().HasMaxLength(8);

        b.HasIndex(x => new { x.TenantId, x.UserId });
    }
}
