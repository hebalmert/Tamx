using Tamx.Domain.EntitiesInven;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tamx.AppInfra.ModelConfig.EntitiesInven;

public class PurchaseDetailConfig : IEntityTypeConfiguration<PurchaseDetail>
{
    public void Configure(EntityTypeBuilder<PurchaseDetail> builder)
    {
        builder.HasKey(item => item.PurchaseDetailId);
        builder.Property(item => item.PurchaseDetailId).HasDefaultValueSql("NEWSEQUENTIALID()");
        builder.Property(item => item.Quantity).HasPrecision(18, 2);
        builder.Property(item => item.UnitCost).HasPrecision(18, 2);
        builder.Property(item => item.TaxRate).HasPrecision(18, 2);
        builder.HasIndex(item => new { item.PurchaseId, item.ProductId }).IsUnique();
        builder.HasOne(item => item.Purchase).WithMany(item => item.Details).HasForeignKey(item => item.PurchaseId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(item => item.Product).WithMany().HasForeignKey(item => item.ProductId).OnDelete(DeleteBehavior.Restrict);
    }
}
