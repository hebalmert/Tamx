using Tamx.Domain.EntitiesDent;
using Tamx.DomainLogic.EnumTypes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tamx.AppInfra.ModelConfig.EntitiesDent;

public class WorkOrderDetailConfig : IEntityTypeConfiguration<WorkOrderDetail>
{
    public void Configure(EntityTypeBuilder<WorkOrderDetail> builder)
    {
        builder.HasKey(item => item.WorkOrderDetailId);
        builder.Property(item => item.WorkOrderDetailId).HasDefaultValueSql("NEWSEQUENTIALID()");
        builder.Property(item => item.UnitPrice).HasPrecision(18, 2);
        builder.Property(item => item.TaxRate).HasPrecision(5, 2);
        builder.Property(item => item.Quantity).HasPrecision(18, 2);
        builder.Property(item => item.ProductQuantity).HasPrecision(18, 2);
        builder.Property(item => item.Status)
            .IsRequired();
        builder.HasIndex(item => new { item.CorporationId, item.WorkOrderId });
        builder.HasOne(item => item.Corporation).WithMany().HasForeignKey(item => item.CorporationId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.WorkOrder).WithMany(order => order.Details)
            .HasForeignKey(item => item.WorkOrderId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.ServiceClient).WithMany()
            .HasForeignKey(item => item.ServiceClientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Product).WithMany(product => product.WorkOrderDetails)
            .HasForeignKey(item => item.ProductId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.ProductStorage).WithMany()
            .HasForeignKey(item => item.ProductStorageId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.ShadeOption).WithMany(shade => shade.WorkOrderDetails)
            .HasForeignKey(item => item.ShadeOptionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Technician).WithMany(technician => technician.WorkOrderDetails)
            .HasForeignKey(item => item.TechnicianId).OnDelete(DeleteBehavior.Restrict);
    }
}
