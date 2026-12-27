using Tamx.Domain.EntitiesSoft;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tamx.AppInfra.ModelConfig.EntitiesSoft;

public class WorkOrderEntryPhotoConfig : IEntityTypeConfiguration<WorkOrderEntryPhoto>
{
    public void Configure(EntityTypeBuilder<WorkOrderEntryPhoto> builder)
    {
        builder.HasKey(x => x.WorkOrderEntryPhotoId);

        builder.Property(x => x.WorkOrderEntryPhotoId)
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        builder.HasIndex(x => new
        {
            x.WorkOrderId,
            x.View
        });

        builder.HasOne(x => x.WorkOrder)
            .WithMany()
            .HasForeignKey(x => x.WorkOrderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Corporation)
            .WithMany()
            .HasForeignKey(x => x.CorporationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
