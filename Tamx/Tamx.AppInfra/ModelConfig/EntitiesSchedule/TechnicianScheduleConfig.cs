using Tamx.Domain.EntitiesSchedule;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tamx.AppInfra.ModelConfig.EntitiesSchedule;

public class TechnicianScheduleConfig : IEntityTypeConfiguration<TechnicianSchedule>
{
    public void Configure(EntityTypeBuilder<TechnicianSchedule> builder)
    {
        builder.HasKey(item => item.TechnicianScheduleId);
        builder.Property(item => item.TechnicianScheduleId)
            .HasDefaultValueSql("NEWSEQUENTIALID()");
        builder.Property(item => item.DateCreatedUtc)
            .HasDefaultValueSql("GETUTCDATE()");
        builder.HasIndex(item => item.WorkOrderDetailId)
            .IsUnique();
        builder.HasIndex(item => new
        {
            item.CorporationId,
            item.TechnicianId,
            item.DateFromUtc,
            item.DateEndUtc
        });
        builder.HasOne(item => item.WorkOrderDetail)
            .WithOne()
            .HasForeignKey<TechnicianSchedule>(item => item.WorkOrderDetailId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(item => item.Technician)
            .WithMany()
            .HasForeignKey(item => item.TechnicianId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Corporation)
            .WithMany()
            .HasForeignKey(item => item.CorporationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
