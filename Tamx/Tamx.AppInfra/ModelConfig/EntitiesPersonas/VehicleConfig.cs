using Tamx.Domain.EntitiesPersonas;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tamx.AppInfra.ModelConfig.EntitiesPersonas;

public class VehicleConfig : IEntityTypeConfiguration<Vehicle>
{
    public void Configure(EntityTypeBuilder<Vehicle> builder)
    {
        builder.HasKey(item => item.VehicleId);
        builder.Property(item => item.VehicleId).HasDefaultValueSql("NEWSEQUENTIALID()");
        builder.Property(item => item.DateCreated).HasColumnType("date");
        builder.HasIndex(item => new { item.CorporationId, item.Plate }).IsUnique();
        builder.HasIndex(item => new { item.CorporationId, item.Vin })
            .IsUnique()
            .HasFilter("[Vin] IS NOT NULL");
        builder.HasIndex(item => new { item.CorporationId, item.ClientId });

        builder.HasOne(item => item.Corporation)
            .WithMany()
            .HasForeignKey(item => item.CorporationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(item => item.Client)
            .WithMany()
            .HasForeignKey(item => item.ClientId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
