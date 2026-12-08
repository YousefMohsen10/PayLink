using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PayLink.Modules.BillerCatalog.Domain.Entities;

namespace PayLink.Modules.BillerCatalog.Infrastructure.Persistence.Configurations;

public sealed class BillerRequiredFieldConfiguration : IEntityTypeConfiguration<BillerRequiredField>
{
    public void Configure(EntityTypeBuilder<BillerRequiredField> builder)
    {
        builder.ToTable("BillerRequiredFields");
        builder.HasKey(field => field.BillerRequiredFieldId);
        builder.Property(field => field.FieldName).HasMaxLength(100).IsRequired();
        builder.Property(field => field.DisplayName).HasMaxLength(200).IsRequired();
        builder.HasIndex(field => new { field.BillerServiceId, field.FieldName }).IsUnique();
        builder.HasOne(field => field.BillerService).WithMany(nameof(BillerService.RequiredFields)).HasForeignKey(field => field.BillerServiceId).OnDelete(DeleteBehavior.Cascade);
    }
}
