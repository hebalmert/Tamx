using Tamx.Domain.EntitiesPayroll;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tamx.AppInfra.ModelConfig.EntitiesPayroll;

public class PayrollDetailConfig : IEntityTypeConfiguration<PayrollDetail>
{
    public void Configure(EntityTypeBuilder<PayrollDetail> builder)
    {
        builder.HasKey(item => item.PayrollDetailId);

        builder.Property(item => item.PayrollDetailId)
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        builder.HasIndex(item => new
        {
            item.CorporationId,
            item.PayrollPeriodId
        });

        builder.Property(item => item.Amount).HasPrecision(18, 2);

        builder.HasOne(item => item.Corporation)
            .WithMany()
            .HasForeignKey(item => item.CorporationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(item => item.Employee)
            .WithMany()
            .HasForeignKey(item => item.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(item => item.PayrollPeriod)
            .WithMany(item => item.Details)
            .HasForeignKey(item => item.PayrollPeriodId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
