using Tamx.Domain.EntitiesPayment;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tamx.AppInfra.ModelConfig.EntitiesPayment;

public class CxCBillDetailConfig : IEntityTypeConfiguration<CxCBillDetail>
{
    public void Configure(EntityTypeBuilder<CxCBillDetail> builder)
    {
        builder.HasKey(item => item.CxCBillDetailId);
        builder.Property(item => item.CxCBillDetailId).HasDefaultValueSql("NEWSEQUENTIALID()");
        builder.HasIndex(item => new { item.CorporationId, item.DateCreated });
        builder.HasIndex(item => new { item.CorporationId, item.PaymentNumber }).IsUnique();
        builder.Property(item => item.PreviousBalance).HasPrecision(18, 2);
        builder.Property(item => item.PaymentAmount).HasPrecision(18, 2);
        builder.Property(item => item.DiscountAmount).HasPrecision(18, 2);
        builder.Property(item => item.RemainingBalance).HasPrecision(18, 2);

        builder.HasOne(item => item.Corporation)
            .WithMany()
            .HasForeignKey(item => item.CorporationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.CxCBill)
            .WithMany(item => item.CxCBillDetails)
            .HasForeignKey(item => item.CxCBillId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
