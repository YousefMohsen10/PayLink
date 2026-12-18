using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PayLink.Modules.BillerCatalog.Domain.Entities;

namespace PayLink.Modules.BillerCatalog.Infrastructure.Persistence.Configurations;

public sealed class BillerServiceConfiguration : IEntityTypeConfiguration<BillerService>
{
    public void Configure(EntityTypeBuilder<BillerService> builder)
    {
        builder.ToTable("BillerServices", table => table.HasCheckConstraint("CK_BillerServices_AmountRange", "[MinimumAmount] > 0 AND [MaximumAmount] >= [MinimumAmount]"));
        builder.HasKey(service => service.BillerServiceId);
        builder.Property(service => service.ServiceCode).HasMaxLength(50).IsRequired();
        builder.HasIndex(service => new { service.BillerId, service.ServiceCode }).IsUnique();
        builder.Property(service => service.Name).HasMaxLength(200).IsRequired();
        builder.Property(service => service.Description).HasMaxLength(500);
        builder.Property(service => service.MinimumAmount).HasPrecision(18, 2).IsRequired();
        builder.Property(service => service.MaximumAmount).HasPrecision(18, 2).IsRequired();
        builder.Property(service => service.SupportsInquiry).IsRequired();
        builder.Property(service => service.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(service => service.CreatedAtUtc).HasColumnType("datetime2").IsRequired();
        builder.HasOne(service => service.Biller).WithMany(nameof(Biller.Services)).HasForeignKey(service => service.BillerId).OnDelete(DeleteBehavior.Restrict);
        builder.Metadata.FindNavigation(nameof(BillerService.RequiredFields))!.SetPropertyAccessMode(PropertyAccessMode.Field);
    }
}
