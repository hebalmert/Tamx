using Tamx.Domain.EntitiesPersonas;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tamx.AppInfra.ModelConfig.EntitiesPersonas;

public class PatientConfig : IEntityTypeConfiguration<Patient>
{
    public void Configure(EntityTypeBuilder<Patient> builder)
    {
        builder.HasKey(x => x.PatientId);
        builder.Property(x => x.PatientId).HasDefaultValueSql("NEWSEQUENTIALID()");
        builder.Property(x => x.DateCreated).HasColumnType("date");
        builder.HasIndex(x => new { x.CorporationId, x.Document }).IsUnique();
        builder.HasOne(x => x.Corporation).WithMany().HasForeignKey(x => x.CorporationId).OnDelete(DeleteBehavior.Restrict);
    }
}
