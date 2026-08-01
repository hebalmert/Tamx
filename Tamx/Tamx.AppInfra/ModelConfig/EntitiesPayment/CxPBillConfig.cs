using Tamx.Domain.EntitiesPayment;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tamx.AppInfra.ModelConfig.EntitiesPayment;

public class CxPBillConfig : IEntityTypeConfiguration<CxPBill>
{
    public void Configure(EntityTypeBuilder<CxPBill> builder)
    {
        builder.HasKey(item => item.CxPBillId);

        builder.Property(item => item.CxPBillId)
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        builder.Property(item => item.PaymentValue)
            .HasPrecision(18, 2);

        builder.Property(item => item.Quantity)
            .HasPrecision(18, 2);

        builder.Property(item => item.Total)
            .HasPrecision(18, 2);

        builder.Property(item => item.Balance)
            .HasPrecision(18, 2);

        builder.HasIndex(item => new
        {
            item.CorporationId,
            item.PaymentOrderNumber
        })
            .IsUnique();

        builder.HasIndex(item => item.WorkOrderDetailId)
            .IsUnique();

        builder.HasIndex(item => new
        {
            item.CorporationId,
            item.TechnicianId,
            item.Paid
        });

        builder.HasOne(item => item.Corporation)
            .WithMany()
            .HasForeignKey(item => item.CorporationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(item => item.WorkOrder)
            .WithMany()
            .HasForeignKey(item => item.WorkOrderId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(item => item.WorkOrderDetail)
            .WithMany()
            .HasForeignKey(item => item.WorkOrderDetailId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(item => item.Technician)
            .WithMany()
            .HasForeignKey(item => item.TechnicianId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
