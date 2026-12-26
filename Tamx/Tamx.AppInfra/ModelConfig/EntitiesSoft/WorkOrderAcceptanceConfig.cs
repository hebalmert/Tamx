using Tamx.Domain.EntitiesSoft;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tamx.AppInfra.ModelConfig.EntitiesSoft;

public class WorkOrderAcceptanceConfig : IEntityTypeConfiguration<WorkOrderAcceptance>
{
    public void Configure(EntityTypeBuilder<WorkOrderAcceptance> builder)
    {
        builder.HasKey(item => item.WorkOrderAcceptanceId);
        builder.Property(item => item.WorkOrderAcceptanceId).HasDefaultValueSql("NEWSEQUENTIALID()");
        builder.HasIndex(item => new { item.CorporationId, item.WorkOrderId }).IsUnique();
        builder.HasOne(item => item.WorkOrder).WithMany().HasForeignKey(item => item.WorkOrderId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Corporation).WithMany().HasForeignKey(item => item.CorporationId).OnDelete(DeleteBehavior.Restrict);
    }
}
