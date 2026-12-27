using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tamx.Domain.EntitiesGen;

namespace Tamx.AppInfra.ModelConfig.EntitiesGen;

public class WorkshopConfig : IEntityTypeConfiguration<Workshop>
{
    public void Configure(EntityTypeBuilder<Workshop> builder)
    {
        builder.HasKey(x => x.WorkshopId);
        builder.Property(x => x.WorkshopId).HasDefaultValueSql("NEWSEQUENTIALID()");
        builder.HasIndex(x => new { x.CorporationId, x.Name }).IsUnique();
        builder.HasOne(x => x.Corporation).WithMany().HasForeignKey(x => x.CorporationId).OnDelete(DeleteBehavior.Restrict);
    }
}
