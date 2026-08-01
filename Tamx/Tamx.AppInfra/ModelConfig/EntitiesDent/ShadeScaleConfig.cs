using Tamx.Domain.EntitiesDent;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tamx.AppInfra.ModelConfig.EntitiesDent;

public class ShadeScaleConfig : IEntityTypeConfiguration<ShadeScale>
{
    public void Configure(EntityTypeBuilder<ShadeScale> builder)
    {
        builder.HasKey(item => item.ShadeScaleId);
        builder.Property(item => item.ShadeScaleId).HasDefaultValueSql("NEWSEQUENTIALID()");
        builder.HasIndex(item => new { item.CorporationId, item.Name }).IsUnique();
        builder.HasOne(item => item.Corporation).WithMany().HasForeignKey(item => item.CorporationId).OnDelete(DeleteBehavior.Restrict);
    }
}
