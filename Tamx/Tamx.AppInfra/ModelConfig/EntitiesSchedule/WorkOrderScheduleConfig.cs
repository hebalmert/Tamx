using Tamx.Domain.EntitiesSchedule;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tamx.AppInfra.ModelConfig.EntitiesSchedule;

public class WorkOrderScheduleConfig : IEntityTypeConfiguration<WorkOrderSchedule>
{
    public void Configure(EntityTypeBuilder<WorkOrderSchedule> builder)
    {
        builder.HasKey(item => item.WorkOrderScheduleId);
        builder.Property(item => item.WorkOrderScheduleId)
            .HasDefaultValueSql("NEWSEQUENTIALID()");
        builder.Property(item => item.DateCreatedUtc)
            .HasDefaultValueSql("GETUTCDATE()");
        builder.HasIndex(item => item.WorkOrderId)
            .IsUnique();
        builder.HasIndex(item => new
        {
            item.CorporationId,
            item.DateFromUtc,
            item.DateEndUtc
        });
        builder.HasOne(item => item.WorkOrder)
            .WithOne()
            .HasForeignKey<WorkOrderSchedule>(item => item.WorkOrderId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(item => item.Corporation)
            .WithMany()
            .HasForeignKey(item => item.CorporationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
