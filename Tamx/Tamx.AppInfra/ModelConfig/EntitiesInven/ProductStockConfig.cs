using Tamx.Domain.EntitiesInven;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tamx.AppInfra.ModelConfig.EntitiesInven;

public class ProductStockConfig : IEntityTypeConfiguration<ProductStock>
{
    public void Configure(EntityTypeBuilder<ProductStock> builder)
    {
        builder.HasKey(item => item.ProductStockId);
        builder.Property(item => item.ProductStockId).HasDefaultValueSql("NEWSEQUENTIALID()");
        builder.Property(item => item.Stock).HasPrecision(18, 2);
        builder.HasIndex(item => new { item.CorporationId, item.ProductId, item.ProductStorageId }).IsUnique();
        builder.HasOne(item => item.Product).WithMany().HasForeignKey(item => item.ProductId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.ProductStorage).WithMany(item => item.ProductStocks).HasForeignKey(item => item.ProductStorageId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Corporation).WithMany().HasForeignKey(item => item.CorporationId).OnDelete(DeleteBehavior.Restrict);
    }
}
