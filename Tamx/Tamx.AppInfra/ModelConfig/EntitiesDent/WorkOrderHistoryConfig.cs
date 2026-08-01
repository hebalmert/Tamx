using Tamx.Domain.EntitiesDent;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tamx.AppInfra.ModelConfig.EntitiesDent;

public class WorkOrderHistoryConfig : IEntityTypeConfiguration<WorkOrderHistory>
{
    public void Configure(EntityTypeBuilder<WorkOrderHistory> builder)
    {
        builder.HasKey(item => item.WorkOrderHistoryId);
        builder.Property(item => item.WorkOrderHistoryId)
            .HasDefaultValueSql("NEWSEQUENTIALID()");
        builder.Property(item => item.DateCreated)
            .IsRequired()
            .HasDefaultValueSql("GETUTCDATE()");
        builder.Property(item => item.UserId).IsRequired();
        builder.Property(item => item.UserByName).IsRequired();
        builder.HasIndex(item => new
        {
            item.CorporationId,
            item.WorkOrderId,
            item.DateCreated
        });
        builder.HasIndex(item => new
        {
            item.CorporationId,
            item.UserId
        });
        builder.HasOne(item => item.Corporation)
            .WithMany()
            .HasForeignKey(item => item.CorporationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.WorkOrder)
            .WithMany(order => order.History)
            .HasForeignKey(item => item.WorkOrderId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
