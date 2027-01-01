using Tamx.Domain.EntitiesSoft;
using Tamx.Domain.EntitiesGen;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tamx.AppInfra.ModelConfig.EntitiesSoft;

public class ServiceClientConfig : IEntityTypeConfiguration<ServiceClient>
{
    public void Configure(EntityTypeBuilder<ServiceClient> builder)
    {
        builder.HasKey(item => item.ServiceClientId);

        builder.Property(item => item.ServiceClientId)
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        builder.HasIndex(item => new
        {
            item.CorporationId,
            item.ServiceCode
        }).IsUnique();

        builder.HasIndex(item => new
        {
            item.CorporationId,
            item.ExternalCode
        }).IsUnique()
            .HasFilter("[ExternalCode] IS NOT NULL");

        builder.Property(item => item.Cost)
            .HasPrecision(18, 2);

        builder.Property(item => item.Price)
            .HasPrecision(18, 2);

        builder.HasOne(item => item.Tax)
            .WithMany(tax => tax.ServiceClients)
            .HasForeignKey(item => item.TaxId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(item => item.ServiceCategory)
            .WithMany(category => category.ServiceClients)
            .HasForeignKey(item => item.ServiceCategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(item => item.Corporation)
            .WithMany()
            .HasForeignKey(item => item.CorporationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
