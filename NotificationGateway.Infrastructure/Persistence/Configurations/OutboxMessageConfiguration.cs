using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NotificationGateway.Domain.Outbox;

namespace NotificationGateway.Infrastructure.Persistence.Configurations;

internal sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> b)
    {
        b.ToTable(DbSchema.Tables.OutboxMessages);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Type).HasMaxLength(128);
        b.Property(x => x.Payload).HasColumnType(DbSchema.MaxText);
        b.Property(x => x.Error).HasMaxLength(1000);
        b.HasIndex(x => new { x.ProcessedAt, x.OccurredAt }).HasFilter(DbSchema.Filters.NotProcessed).HasDatabaseName(DbSchema.Indexes.OutboxPending);
    }
}
