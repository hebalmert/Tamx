using Tamx.Domain.EntitiesPayment;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tamx.AppInfra.ModelConfig.EntitiesPayment;

public class CxCBillConfig : IEntityTypeConfiguration<CxCBill>
{
    public void Configure(EntityTypeBuilder<CxCBill> builder)
    {
        builder.HasKey(item => item.CxCBillId);
        builder.Property(item => item.CxCBillId).HasDefaultValueSql("NEWSEQUENTIALID()");
        builder.HasIndex(item => new { item.CorporationId, item.SellId }).IsUnique();
        builder.HasIndex(item => new { item.CorporationId, item.CollectionNumber }).IsUnique();
        builder.Property(item => item.Total).HasPrecision(18, 2);
        builder.Property(item => item.Balance).HasPrecision(18, 2);

        builder.HasOne(item => item.Corporation)
            .WithMany()
            .HasForeignKey(item => item.CorporationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Sell)
            .WithMany(item => item.CxCBills)
            .HasForeignKey(item => item.SellId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
