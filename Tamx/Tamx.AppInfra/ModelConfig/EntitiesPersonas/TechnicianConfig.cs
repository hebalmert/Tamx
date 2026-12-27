using Tamx.Domain.EntitiesPersonas;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tamx.AppInfra.ModelConfig.EntitiesPersonas;

public class TechnicianConfig : IEntityTypeConfiguration<Technician>
{
    public void Configure(EntityTypeBuilder<Technician> builder)
    {
        builder.HasOne(x => x.Workshop).WithMany().HasForeignKey(x => x.WorkshopId).OnDelete(DeleteBehavior.Restrict);
        builder.HasKey(x => x.TechnicianId);
        builder.Property(x => x.TechnicianId).HasDefaultValueSql("NEWSEQUENTIALID()");
        builder.Property(x => x.DateCreated).HasColumnType("date");
        builder.HasIndex(x => x.UserName).IsUnique();
        builder.HasIndex(x => x.Email).IsUnique();
        builder.HasIndex(x => new { x.CorporationId, x.Document }).IsUnique();
        builder.HasOne(x => x.Corporation).WithMany().HasForeignKey(x => x.CorporationId).OnDelete(DeleteBehavior.Restrict);
    }
}
