using Tamx.Domain.EntitiesSoft;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tamx.AppInfra.ModelConfig.EntitiesSoft;

public class WorkOrderDetailHistoryConfig : IEntityTypeConfiguration<WorkOrderDetailHistory>
{
    public void Configure(EntityTypeBuilder<WorkOrderDetailHistory> builder)
    {
        builder.HasKey(item => item.WorkOrderDetailHistoryId);
        builder.Property(item => item.WorkOrderDetailHistoryId)
            .HasDefaultValueSql("NEWSEQUENTIALID()");
        builder.Property(item => item.DateCreated)
            .IsRequired()
            .HasDefaultValueSql("GETUTCDATE()");
        builder.Property(item => item.UserId).IsRequired();
        builder.Property(item => item.UserByName).IsRequired();
        builder.HasIndex(item => new
        {
            item.CorporationId,
            item.WorkOrderDetailId,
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
        builder.HasOne(item => item.WorkOrderDetail)
            .WithMany(detail => detail.History)
            .HasForeignKey(item => item.WorkOrderDetailId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
