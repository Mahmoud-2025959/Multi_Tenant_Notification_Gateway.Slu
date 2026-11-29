using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NotificationGateway.Domain.Providers;
using NotificationGateway.Domain.Tenants;

namespace NotificationGateway.Infrastructure.Persistence.Configurations;

internal sealed class ChannelProviderAssignmentConfiguration : IEntityTypeConfiguration<ChannelProviderAssignment>
{
    public void Configure(EntityTypeBuilder<ChannelProviderAssignment> b)
    {
        b.ToTable(DbSchema.Tables.ChannelProviderAssignments);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Channel).HasConversion<string>().HasMaxLength(16);

        b.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.ProviderConfiguration).WithMany().HasForeignKey(x => x.ProviderConfigurationId).OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => new { x.TenantId, x.Channel, x.Order }).IsUnique();
        b.HasIndex(x => new { x.TenantId, x.Channel, x.ProviderConfigurationId }).IsUnique();
    }
}
