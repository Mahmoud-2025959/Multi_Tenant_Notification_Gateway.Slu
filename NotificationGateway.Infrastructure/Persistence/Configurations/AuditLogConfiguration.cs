using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NotificationGateway.Domain.Auditing;

namespace NotificationGateway.Infrastructure.Persistence.Configurations;

internal sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> b)
    {
        b.ToTable(DbSchema.Tables.AuditLogs);
        b.HasKey(x => x.Id);
        b.Property(x => x.UserId).HasMaxLength(128);
        b.Property(x => x.Action).HasMaxLength(32);
        b.Property(x => x.EntityType).HasMaxLength(128);
        b.Property(x => x.EntityId).HasMaxLength(128);
        b.Property(x => x.ChangesJson).HasColumnType(DbSchema.MaxText);
        b.HasIndex(x => new { x.TenantId, x.At });
    }
}
