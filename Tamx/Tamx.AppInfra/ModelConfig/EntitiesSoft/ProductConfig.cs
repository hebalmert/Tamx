using Tamx.Domain.EntitiesSoft;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tamx.AppInfra.ModelConfig.EntitiesSoft;

public class ProductConfig : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.HasKey(item => item.ProductId);
        builder.Property(item => item.ProductId).HasDefaultValueSql("NEWSEQUENTIALID()");
        builder.Property(item => item.Cost).HasPrecision(18, 2);
        builder.Property(item => item.Price).HasPrecision(18, 2);
        builder.HasIndex(item => new { item.CorporationId, item.Name }).IsUnique();
        builder.HasOne(item => item.Corporation).WithMany().HasForeignKey(item => item.CorporationId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.ProductCategory).WithMany(category => category.Products)
            .HasForeignKey(item => item.ProductCategoryId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Tax).WithMany().HasForeignKey(item => item.TaxId).OnDelete(DeleteBehavior.Restrict);
    }
}
