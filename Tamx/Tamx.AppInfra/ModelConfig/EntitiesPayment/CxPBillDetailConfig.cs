using Tamx.Domain.EntitiesPayment;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tamx.AppInfra.ModelConfig.EntitiesPayment;

public class CxPBillDetailConfig : IEntityTypeConfiguration<CxPBillDetail>
{
    public void Configure(EntityTypeBuilder<CxPBillDetail> builder)
    {
        builder.HasKey(item => item.CxPBillDetailId);

        builder.Property(item => item.CxPBillDetailId)
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        builder.Property(item => item.PreviousBalance)
            .HasPrecision(18, 2);

        builder.Property(item => item.PaymentAmount)
            .HasPrecision(18, 2);

        builder.Property(item => item.RemainingBalance)
            .HasPrecision(18, 2);

        builder.HasIndex(item => new
        {
            item.CorporationId,
            item.DateCreated
        });

        builder.HasOne(item => item.Corporation)
            .WithMany()
            .HasForeignKey(item => item.CorporationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(item => item.CxPBill)
            .WithMany(item => item.CxPBillDetails)
            .HasForeignKey(item => item.CxPBillId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
