using Tamx.Domain.EntitiesDent;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tamx.AppInfra.ModelConfig.EntitiesDent;

public class WorkOrderDetailToothConfig : IEntityTypeConfiguration<WorkOrderDetailTooth>
{
    public void Configure(EntityTypeBuilder<WorkOrderDetailTooth> builder)
    {
        builder.HasKey(item => item.WorkOrderDetailToothId);
        builder.Property(item => item.WorkOrderDetailToothId).HasDefaultValueSql("NEWSEQUENTIALID()");
        builder.HasIndex(item => new { item.WorkOrderDetailId, item.ToothNumber }).IsUnique();
        builder.HasIndex(item => new { item.CorporationId, item.WorkOrderDetailId });
        builder.HasOne(item => item.Corporation).WithMany().HasForeignKey(item => item.CorporationId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.WorkOrderDetail).WithMany(detail => detail.Teeth)
            .HasForeignKey(item => item.WorkOrderDetailId).OnDelete(DeleteBehavior.Cascade);
    }
}
