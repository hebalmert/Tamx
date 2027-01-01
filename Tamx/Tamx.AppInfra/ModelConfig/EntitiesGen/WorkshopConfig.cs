using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tamx.Domain.EntitiesGen;

namespace Tamx.AppInfra.ModelConfig.EntitiesGen;

public class WorkshopConfig : IEntityTypeConfiguration<Workshop>
{
    public void Configure(EntityTypeBuilder<Workshop> builder)
    {
        builder.HasKey(x => x.WorkshopId);
        builder.Property(x => x.Bays).HasDefaultValue(1).HasSentinel(-1);
        builder.Property(x => x.DayFrom).HasDefaultValue(DayOfWeek.Monday).HasSentinel((DayOfWeek)(-1));
        builder.Property(x => x.DayTo).HasDefaultValue(DayOfWeek.Saturday).HasSentinel((DayOfWeek)(-1));
        builder.Property(x => x.OpenTime).HasDefaultValue(new TimeOnly(8, 0)).HasSentinel(TimeOnly.MaxValue);
        builder.Property(x => x.CloseTime).HasDefaultValue(new TimeOnly(18, 0)).HasSentinel(TimeOnly.MaxValue);
        builder.Property(x => x.WorkshopId).HasDefaultValueSql("NEWSEQUENTIALID()");
        builder.HasIndex(x => new { x.CorporationId, x.Name }).IsUnique();
        builder.HasOne(x => x.Corporation).WithMany().HasForeignKey(x => x.CorporationId).OnDelete(DeleteBehavior.Restrict);
    }
}
