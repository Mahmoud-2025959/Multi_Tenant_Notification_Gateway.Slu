using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NotificationGateway.Domain.Providers;
using NotificationGateway.Domain.Tenants;

namespace NotificationGateway.Infrastructure.Persistence.Configurations;

internal sealed class TenantProviderConfigurationConfiguration : IEntityTypeConfiguration<TenantProviderConfiguration>
{
    public void Configure(EntityTypeBuilder<TenantProviderConfiguration> b)
    {
        b.ToTable(DbSchema.Tables.TenantProviderConfigurations);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.ProviderKey).HasMaxLength(64).IsRequired();
        b.Property(x => x.Channel).HasConversion<string>().HasMaxLength(16);
        b.Property(x => x.Name).HasMaxLength(128).IsRequired();
        b.Property(x => x.SettingsJson).HasMaxLength(4000);
        b.Property(x => x.EncryptedSecrets).HasMaxLength(4000).IsRequired();
        b.Property(x => x.SenderIdentity).HasMaxLength(256);
        b.Property(x => x.CostCurrency).HasMaxLength(3);
        b.Property(x => x.RowVersion).IsRowVersion();
        b.Ignore(x => x.IsShared);

        b.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<NotificationProvider>().WithMany().HasForeignKey(x => x.ProviderKey).OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => new { x.TenantId, x.Channel, x.IsActive });
    }
}
