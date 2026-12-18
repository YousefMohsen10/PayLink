using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PayLink.Modules.BillerCatalog.Domain.Entities;

namespace PayLink.Modules.BillerCatalog.Infrastructure.Persistence.Configurations;

public sealed class BillerConfiguration : IEntityTypeConfiguration<Biller>
{
    public void Configure(EntityTypeBuilder<Biller> builder)
    {
        builder.ToTable("Billers");
        builder.HasKey(biller => biller.BillerId);
        builder.Property(biller => biller.BillerCode).HasMaxLength(50).IsRequired();
        builder.HasIndex(biller => biller.BillerCode).IsUnique();
        builder.Property(biller => biller.Name).HasMaxLength(200).IsRequired();
        builder.Property(biller => biller.Category).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(biller => biller.Protocol).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(biller => biller.IntegrationType).HasMaxLength(30).IsRequired();
        builder.Property(biller => biller.AdapterKey).HasMaxLength(100).IsRequired();
        builder.Property(biller => biller.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(biller => biller.CreatedAtUtc).HasColumnType("datetime2").IsRequired();
        builder.Property(biller => biller.UpdatedAtUtc).HasColumnType("datetime2");
        builder.Metadata.FindNavigation(nameof(Biller.Services))!.SetPropertyAccessMode(PropertyAccessMode.Field);
    }
}
