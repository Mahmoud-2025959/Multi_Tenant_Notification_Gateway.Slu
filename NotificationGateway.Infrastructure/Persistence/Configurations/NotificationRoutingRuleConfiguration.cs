using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NotificationGateway.Domain.Routing;
using NotificationGateway.Domain.Tenants;

namespace NotificationGateway.Infrastructure.Persistence.Configurations;

internal sealed class NotificationRoutingRuleConfiguration : IEntityTypeConfiguration<NotificationRoutingRule>
{
    public void Configure(EntityTypeBuilder<NotificationRoutingRule> b)
    {
        b.ToTable(DbSchema.Tables.NotificationRoutingRules);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Name).HasMaxLength(128);
        b.Property(x => x.NotificationType).HasMaxLength(128);
        b.Property(x => x.MinPriority).HasConversion<int?>();
        b.Property(x => x.Channels).HasMaxLength(256);
        b.Ignore(x => x.ChannelList);
        b.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.TenantId, x.IsActive, x.Order });
    }
}
