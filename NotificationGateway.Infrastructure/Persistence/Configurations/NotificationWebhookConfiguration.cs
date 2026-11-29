using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NotificationGateway.Domain.Providers;
using NotificationGateway.Domain.Tenants;
using NotificationGateway.Domain.Webhooks;

namespace NotificationGateway.Infrastructure.Persistence.Configurations;

internal sealed class NotificationWebhookConfiguration : IEntityTypeConfiguration<NotificationWebhook>
{
    public void Configure(EntityTypeBuilder<NotificationWebhook> b)
    {
        b.ToTable(DbSchema.Tables.NotificationWebhooks);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.ProviderKey).HasMaxLength(64);
        b.Property(x => x.PublicToken).HasMaxLength(64).IsRequired();
        b.Property(x => x.EncryptedSigningSecret).HasMaxLength(2000).IsRequired();
        b.Property(x => x.PreviousEncryptedSigningSecret).HasMaxLength(2000);
        b.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<TenantProviderConfiguration>().WithMany().HasForeignKey(x => x.ProviderConfigurationId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.PublicToken).IsUnique();
        b.HasIndex(x => new { x.TenantId, x.ProviderConfigurationId });
    }
}
