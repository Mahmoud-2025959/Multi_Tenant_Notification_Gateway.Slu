using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NotificationGateway.Domain.Providers;
using NotificationGateway.Domain.Tenants;

namespace NotificationGateway.Infrastructure.Persistence.Configurations;

internal sealed class TenantChannelSettingConfiguration : IEntityTypeConfiguration<TenantChannelSetting>
{
    public void Configure(EntityTypeBuilder<TenantChannelSetting> b)
    {
        b.ToTable(DbSchema.Tables.TenantChannelSettings);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Channel).HasConversion<string>().HasMaxLength(16);
        b.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.TenantId, x.Channel }).IsUnique();
    }
}
