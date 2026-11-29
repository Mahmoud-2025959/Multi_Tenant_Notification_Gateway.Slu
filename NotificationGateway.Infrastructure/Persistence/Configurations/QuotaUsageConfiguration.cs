using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NotificationGateway.Domain.Quotas;
using NotificationGateway.Domain.Tenants;

namespace NotificationGateway.Infrastructure.Persistence.Configurations;

internal sealed class QuotaUsageConfiguration : IEntityTypeConfiguration<QuotaUsage>
{
    public void Configure(EntityTypeBuilder<QuotaUsage> b)
    {
        b.ToTable(DbSchema.Tables.NotificationQuotaUsages);
        b.HasKey(x => new { x.TenantId, x.ChannelKey, x.PeriodKey });
        b.Property(x => x.ChannelKey).HasMaxLength(16);
        b.Property(x => x.PeriodKey).HasMaxLength(10);
        b.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
    }
}
