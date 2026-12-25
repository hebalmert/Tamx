using Tamx.Domain.EntitiesDent;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tamx.AppInfra.ModelConfig.EntitiesDent;

public class WorkOrderPaymentConfig : IEntityTypeConfiguration<WorkOrderPayment>
{
    public void Configure(EntityTypeBuilder<WorkOrderPayment> builder)
    {
        builder.HasKey(item => item.WorkOrderPaymentId);
        builder.Property(item => item.WorkOrderPaymentId).HasDefaultValueSql("NEWSEQUENTIALID()");
        builder.Property(item => item.Amount).HasPrecision(18, 2);
        builder.HasIndex(item => new { item.CorporationId, item.WorkOrderId });

        builder.HasOne(item => item.WorkOrder).WithMany().HasForeignKey(item => item.WorkOrderId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Corporation).WithMany().HasForeignKey(item => item.CorporationId).OnDelete(DeleteBehavior.Restrict);
    }
}
