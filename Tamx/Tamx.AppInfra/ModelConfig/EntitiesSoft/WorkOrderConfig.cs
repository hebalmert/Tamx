using Tamx.Domain.EntitiesSoft;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tamx.AppInfra.ModelConfig.EntitiesSoft;

public class WorkOrderConfig : IEntityTypeConfiguration<WorkOrder>
{
    public void Configure(EntityTypeBuilder<WorkOrder> builder)
    {
        builder.HasOne(x => x.Workshop).WithMany().HasForeignKey(x => x.WorkshopId).OnDelete(DeleteBehavior.Restrict);
        builder.HasKey(item => item.WorkOrderId);
        builder.Property(item => item.WorkOrderId).HasDefaultValueSql("NEWSEQUENTIALID()");
        builder.HasIndex(item => new { item.CorporationId, item.WorkOrderNumber }).IsUnique();
        builder.HasIndex(item => new { item.CorporationId, item.DateCreated });
        builder.HasIndex(item => new { item.CorporationId, item.UserId });
        builder.Property(item => item.DateCreated).IsRequired().HasDefaultValueSql("GETUTCDATE()");
        builder.Property(item => item.UserId).IsRequired();
        builder.Property(item => item.RegisterByName).IsRequired();
        builder.Property(item => item.Total).HasPrecision(18, 2);
        builder.HasOne(item => item.Corporation).WithMany().HasForeignKey(item => item.CorporationId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Client).WithMany().HasForeignKey(item => item.ClientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Vehicle).WithMany().HasForeignKey(item => item.VehicleId).OnDelete(DeleteBehavior.Restrict);
    }
}
