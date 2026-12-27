using Tamx.Domain.EntitiesSoft;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tamx.AppInfra.ModelConfig.EntitiesSoft;

public class WorkOrderDetailPartConfig : IEntityTypeConfiguration<WorkOrderDetailPart>
{
    public void Configure(EntityTypeBuilder<WorkOrderDetailPart> builder)
    {
        builder.HasKey(item => item.WorkOrderDetailPartId);
        builder.Property(item => item.WorkOrderDetailPartId)
            .HasDefaultValueSql("NEWSEQUENTIALID()");
        builder.Property(item => item.Quantity).HasPrecision(18, 2);
        builder.Property(item => item.UnitPrice).HasPrecision(18, 2);
        builder.Property(item => item.TaxRate).HasPrecision(5, 2);
        builder.HasIndex(item => new
        {
            item.CorporationId,
            item.WorkOrderId,
            item.ProductId,
            item.ProductStorageId
        });
        builder.HasOne(item => item.Corporation).WithMany()
            .HasForeignKey(item => item.CorporationId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.WorkOrder).WithMany(item => item.Parts)
            .HasForeignKey(item => item.WorkOrderId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.WorkOrderDetail).WithMany()
            .HasForeignKey(item => item.WorkOrderDetailId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Product).WithMany()
            .HasForeignKey(item => item.ProductId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.ProductStorage).WithMany()
            .HasForeignKey(item => item.ProductStorageId).OnDelete(DeleteBehavior.Restrict);
    }
}
