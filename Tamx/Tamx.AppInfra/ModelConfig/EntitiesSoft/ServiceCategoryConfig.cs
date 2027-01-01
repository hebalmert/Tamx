using Tamx.Domain.EntitiesSoft;
using Tamx.Domain.EntitiesGen;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tamx.AppInfra.ModelConfig.EntitiesSoft;

public class ServiceCategoryConfig : IEntityTypeConfiguration<ServiceCategory>
{
    public void Configure(EntityTypeBuilder<ServiceCategory> builder)
    {
        builder.HasKey(item => item.ServiceCategoryId);

        builder.Property(item => item.ServiceCategoryId)
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        builder.HasIndex(item => new
        {
            item.CorporationId,
            item.Name
        }).IsUnique();

        builder.HasOne(item => item.Corporation)
            .WithMany()
            .HasForeignKey(item => item.CorporationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
