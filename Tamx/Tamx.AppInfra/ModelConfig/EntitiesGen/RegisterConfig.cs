using Tamx.Domain.EntitiesGen;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tamx.AppInfra.ModelConfig.EntitiesGen;

public class RegisterConfig : IEntityTypeConfiguration<Register>
{
    public void Configure(EntityTypeBuilder<Register> builder)
    {
        builder.HasKey(item => item.RegisterId);

        builder.Property(item => item.RegisterId)
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        builder.HasIndex(item => item.CorporationId)
            .IsUnique();

        builder.HasOne(item => item.Corporation)
            .WithMany()
            .HasForeignKey(item => item.CorporationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
