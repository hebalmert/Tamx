using Tamx.Domain.EntitiesGen;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tamx.AppInfra.ModelConfig.EntitiesGen;

public class ZoneConfig : IEntityTypeConfiguration<Zone>
{
    public void Configure(EntityTypeBuilder<Zone> builder)
    {
        builder.HasKey(x => x.ZoneId);

        builder.Property(x => x.ZoneId)
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        builder.HasIndex(x => new
        {
            x.CorporationId,
            x.StateId,
            x.CityId,
            x.ZoneName
        }).IsUnique();

        builder.HasOne(x => x.City)
            .WithMany()
            .HasForeignKey(x => x.CityId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.State)
            .WithMany()
            .HasForeignKey(x => x.StateId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Corporation)
            .WithMany()
            .HasForeignKey(x => x.CorporationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
