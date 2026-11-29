using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NotificationGateway.Domain.Providers;

namespace NotificationGateway.Infrastructure.Persistence.Configurations;

internal sealed class NotificationProviderConfiguration : IEntityTypeConfiguration<NotificationProvider>
{
    public void Configure(EntityTypeBuilder<NotificationProvider> b)
    {
        b.ToTable(DbSchema.Tables.NotificationProviders);
        b.HasKey(x => x.Key);
        b.Property(x => x.Key).HasMaxLength(64);
        b.Property(x => x.Channel).HasConversion<string>().HasMaxLength(16);
        b.Property(x => x.DisplayName).HasMaxLength(128);
        b.Property(x => x.CostCurrency).HasMaxLength(3);
    }
}
