using Tamx.Domain.EntitiesPayroll;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tamx.AppInfra.ModelConfig.EntitiesPayroll;

public class EmployeeConfig : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        builder.HasKey(item => item.EmployeeId);

        builder.Property(item => item.EmployeeId)
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        builder.HasIndex(item => new
        {
            item.CorporationId,
            item.Document
        }).IsUnique();

        builder.Property(item => item.MonthlySalary).HasPrecision(18, 2);

        builder.HasOne(item => item.Corporation)
            .WithMany()
            .HasForeignKey(item => item.CorporationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(item => item.Technician)
            .WithMany()
            .HasForeignKey(item => item.TechnicianId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
