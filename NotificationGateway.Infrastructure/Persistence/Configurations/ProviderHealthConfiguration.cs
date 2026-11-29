using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NotificationGateway.Domain.Providers;

namespace NotificationGateway.Infrastructure.Persistence.Configurations;

internal sealed class ProviderHealthConfiguration : IEntityTypeConfiguration<ProviderHealth>
{
    public void Configure(EntityTypeBuilder<ProviderHealth> b)
    {
        b.ToTable(DbSchema.Tables.ProviderHealth);
        b.HasKey(x => x.ProviderConfigurationId);
        b.Property(x => x.State).HasConversion<string>().HasMaxLength(16);
        b.Property(x => x.LastError).HasMaxLength(500);
        b.HasOne<TenantProviderConfiguration>().WithOne().HasForeignKey<ProviderHealth>(x => x.ProviderConfigurationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
