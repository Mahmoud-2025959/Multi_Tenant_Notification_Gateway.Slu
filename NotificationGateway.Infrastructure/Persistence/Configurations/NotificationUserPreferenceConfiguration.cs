using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NotificationGateway.Domain.Preferences;
using NotificationGateway.Domain.Tenants;

namespace NotificationGateway.Infrastructure.Persistence.Configurations;

internal sealed class NotificationUserPreferenceConfiguration : IEntityTypeConfiguration<NotificationUserPreference>
{
    public void Configure(EntityTypeBuilder<NotificationUserPreference> b)
    {
        b.ToTable(DbSchema.Tables.NotificationUserPreferences);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.UserId).HasMaxLength(128).IsRequired();
        b.Property(x => x.Language).HasConversion<string>().HasMaxLength(8);
        b.Property(x => x.DisabledChannels).HasMaxLength(256);
        b.Property(x => x.PreferredChannels).HasMaxLength(256).HasDefaultValue(string.Empty);
        b.Ignore(x => x.PreferredChannelSet);
        b.Property(x => x.DisabledNotificationTypes).HasMaxLength(2000);
        b.Property(x => x.TimeZoneId).HasMaxLength(64);
        b.Ignore(x => x.DisabledChannelSet);
        b.Ignore(x => x.DisabledTypeSet);
        b.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.TenantId, x.UserId }).IsUnique();
    }
}
