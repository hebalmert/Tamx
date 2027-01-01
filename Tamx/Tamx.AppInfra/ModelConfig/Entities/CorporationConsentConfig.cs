using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tamx.Domain.Entities;

namespace Tamx.AppInfra.ModelConfig.Entities;

public class CorporationConsentConfig : IEntityTypeConfiguration<CorporationConsent>
{
    public void Configure(EntityTypeBuilder<CorporationConsent> builder)
    {
        builder.HasKey(x => x.CorporationConsentId);
        builder.Property(x => x.CorporationConsentId).HasDefaultValueSql("NEWSEQUENTIALID()");
        builder.HasIndex(x => new { x.CorporationId, x.Version });
        //Evitar el borrado en cascada
        builder.HasOne(x => x.Corporation).WithMany().OnDelete(DeleteBehavior.Restrict);
    }
}
