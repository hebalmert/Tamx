using Tamx.Domain.EntitiesDent;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tamx.AppInfra.ModelConfig.EntitiesDent;

public class ShadeOptionConfig : IEntityTypeConfiguration<ShadeOption>
{
    public void Configure(EntityTypeBuilder<ShadeOption> builder)
    {
        builder.HasKey(item => item.ShadeOptionId);
        builder.Property(item => item.ShadeOptionId).HasDefaultValueSql("NEWSEQUENTIALID()");
        builder.HasIndex(item => new { item.CorporationId, item.ShadeScaleId, item.Code }).IsUnique();
        builder.HasOne(item => item.Corporation).WithMany().HasForeignKey(item => item.CorporationId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.ShadeScale).WithMany(scale => scale.ShadeOptions)
            .HasForeignKey(item => item.ShadeScaleId).OnDelete(DeleteBehavior.Restrict);
    }
}
