using Tamx.Domain.EntitiesPayroll;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tamx.AppInfra.ModelConfig.EntitiesPayroll;

public class PayrollPeriodConfig : IEntityTypeConfiguration<PayrollPeriod>
{
    public void Configure(EntityTypeBuilder<PayrollPeriod> builder)
    {
        builder.HasKey(item => item.PayrollPeriodId);

        builder.Property(item => item.PayrollPeriodId)
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        builder.HasIndex(item => new
        {
            item.CorporationId,
            item.DateCreated
        });

        builder.Property(item => item.Total).HasPrecision(18, 2);

        builder.HasOne(item => item.Corporation)
            .WithMany()
            .HasForeignKey(item => item.CorporationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
