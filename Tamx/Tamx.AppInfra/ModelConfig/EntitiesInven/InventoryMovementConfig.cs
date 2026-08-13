using Tamx.Domain.EntitiesInven;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tamx.AppInfra.ModelConfig.EntitiesInven;

public class InventoryMovementConfig : IEntityTypeConfiguration<InventoryMovement>
{
    public void Configure(EntityTypeBuilder<InventoryMovement> builder)
    {
        builder.HasKey(item => item.InventoryMovementId);
        builder.Property(item => item.InventoryMovementId).HasDefaultValueSql("NEWSEQUENTIALID()");
        builder.Property(item => item.Quantity).HasPrecision(18, 2);
        builder.Property(item => item.StockBefore).HasPrecision(18, 2);
        builder.Property(item => item.StockAfter).HasPrecision(18, 2);
        builder.HasIndex(item => new { item.CorporationId, item.WorkOrderDetailPartId, item.MovementType })
            .IsUnique()
            .HasFilter("[WorkOrderDetailPartId] IS NOT NULL");
        builder.HasOne(item => item.Product).WithMany().HasForeignKey(item => item.ProductId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.ProductStorage).WithMany().HasForeignKey(item => item.ProductStorageId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.WorkOrder).WithMany().HasForeignKey(item => item.WorkOrderId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.WorkOrderDetail).WithMany().HasForeignKey(item => item.WorkOrderDetailId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.WorkOrderDetailPart).WithMany().HasForeignKey(item => item.WorkOrderDetailPartId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Corporation).WithMany().HasForeignKey(item => item.CorporationId).OnDelete(DeleteBehavior.Restrict);
    }
}
