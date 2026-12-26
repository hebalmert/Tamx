using Tamx.Domain.EntitiesSoft;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tamx.AppInfra.ModelConfig.EntitiesSoft;

public class WorkOrderDetailImageConfig : IEntityTypeConfiguration<WorkOrderDetailImage>
{
    public void Configure(EntityTypeBuilder<WorkOrderDetailImage> builder)
    {
        builder.HasKey(x => x.WorkOrderDetailImageId);

        builder.Property(x => x.WorkOrderDetailImageId)
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        builder.HasIndex(x => new
        {
            x.WorkOrderDetailId,
            x.ImageType
        });

        builder.HasOne(x => x.WorkOrderDetail)
            .WithMany()
            .HasForeignKey(x => x.WorkOrderDetailId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Corporation)
            .WithMany()
            .HasForeignKey(x => x.CorporationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
