using Tamx.Domain.EntitiesTechnical;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tamx.AppInfra.ModelConfig.EntitiesTechnical;

public class TecPaymentConfigConfig : IEntityTypeConfiguration<TecPaymentConfig>
{
    public void Configure(EntityTypeBuilder<TecPaymentConfig> builder)
    {
        builder.HasKey(x => x.TecPaymentConfigId);
        builder.Property(x => x.TecPaymentConfigId).HasDefaultValueSql("NEWSEQUENTIALID()");
        builder.Property(x => x.PaymentValue).HasPrecision(18, 2);
        builder.HasIndex(x => x.TechnicianId).IsUnique();
        builder.HasIndex(x => new { x.CorporationId, x.LastModifiedDate });
        builder.HasIndex(x => new { x.CorporationId, x.LastModifiedByUserId });
        builder.HasOne(x => x.Technician)
            .WithOne(x => x.TecPaymentConfig)
            .HasForeignKey<TecPaymentConfig>(x => x.TechnicianId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Corporation).WithMany().HasForeignKey(x => x.CorporationId).OnDelete(DeleteBehavior.Restrict);
    }
}
