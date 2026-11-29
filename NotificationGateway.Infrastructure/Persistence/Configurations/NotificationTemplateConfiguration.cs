using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NotificationGateway.Domain.Templates;
using NotificationGateway.Domain.Tenants;

namespace NotificationGateway.Infrastructure.Persistence.Configurations;

internal sealed class NotificationTemplateConfiguration : IEntityTypeConfiguration<NotificationTemplate>
{
    public void Configure(EntityTypeBuilder<NotificationTemplate> b)
    {
        b.ToTable(DbSchema.Tables.NotificationTemplates);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Code).HasMaxLength(128).IsRequired();
        b.Property(x => x.Channel).HasConversion<string>().HasMaxLength(16);
        b.Property(x => x.Language).HasConversion<string>().HasMaxLength(8);
        b.Property(x => x.Subject).HasMaxLength(512);
        b.Property(x => x.Body).HasColumnType(DbSchema.MaxText);
        b.Property(x => x.Placeholders).HasMaxLength(1000);
        b.Property(x => x.CreatedBy).HasMaxLength(128);
        b.Ignore(x => x.PlaceholderNames);

        b.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);

        // Versioning: each (owner, code, channel, language) has unique version numbers.
        // SQL Server treats NULL TenantId values as equal in a unique index, which is exactly right for shared templates.
        b.HasIndex(x => new { x.TenantId, x.Code, x.Channel, x.Language, x.Version }).IsUnique();
        b.HasIndex(x => new { x.Code, x.Channel, x.Language, x.IsActive });
    }
}
