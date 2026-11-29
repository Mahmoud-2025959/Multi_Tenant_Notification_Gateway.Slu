using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NotificationGateway.Domain.Webhooks;

namespace NotificationGateway.Infrastructure.Persistence.Configurations;

internal sealed class ProcessedWebhookEventConfiguration : IEntityTypeConfiguration<ProcessedWebhookEvent>
{
    public void Configure(EntityTypeBuilder<ProcessedWebhookEvent> b)
    {
        b.ToTable(DbSchema.Tables.ProcessedWebhookEvents);
        b.HasKey(x => x.Id);
        b.Property(x => x.ProviderKey).HasMaxLength(64);
        b.Property(x => x.EventId).HasMaxLength(256);
        b.HasIndex(x => new { x.ProviderKey, x.EventId }).IsUnique();   // replay protection
        b.HasIndex(x => x.ReceivedAt);                                  // retention clean-up
    }
}
