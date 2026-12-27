using Tamx.Domain.EntitiesInven;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tamx.AppInfra.ModelConfig.EntitiesInven;

public class PurchaseConfig : IEntityTypeConfiguration<Purchase>
{
    public void Configure(EntityTypeBuilder<Purchase> builder)
    {
        builder.HasKey(item => item.PurchaseId);
        builder.Property(item => item.PurchaseId).HasDefaultValueSql("NEWSEQUENTIALID()");
        builder.HasIndex(item => new { item.CorporationId, item.PurchaseNumber }).IsUnique();
        builder.HasOne(item => item.Corporation).WithMany().HasForeignKey(item => item.CorporationId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.ProductStorage).WithMany().HasForeignKey(item => item.ProductStorageId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Supplier).WithMany().HasForeignKey(item => item.SupplierId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(item => new { item.CorporationId, item.SupplierId, item.InvoiceNumber });
    }
}
