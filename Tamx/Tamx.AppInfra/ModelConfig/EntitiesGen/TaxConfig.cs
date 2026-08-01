using Tamx.Domain.EntitiesGen;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tamx.AppInfra.ModelConfig.EntitiesGen;

public class TaxConfig : IEntityTypeConfiguration<Tax>
{
    public void Configure(EntityTypeBuilder<Tax> builder)
    {
        builder.HasKey(x => x.TaxId);
        builder.Property(x => x.TaxId).HasDefaultValueSql("NEWSEQUENTIALID()");
        builder.Property(x => x.Rate).HasPrecision(5, 2);
        builder.HasIndex(x => new { x.CorporationId, x.TaxName }).IsUnique();
        builder.HasOne(x => x.Corporation).WithMany().HasForeignKey(x => x.CorporationId).OnDelete(DeleteBehavior.Restrict);
    }
}
