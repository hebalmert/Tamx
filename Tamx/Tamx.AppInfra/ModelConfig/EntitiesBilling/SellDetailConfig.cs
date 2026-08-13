using Tamx.Domain.EntitiesBilling;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tamx.AppInfra.ModelConfig.EntitiesBilling;

public class SellDetailConfig : IEntityTypeConfiguration<SellDetail>
{
    public void Configure(EntityTypeBuilder<SellDetail> builder)
    {
        builder.HasKey(item => item.SellDetailId);
        builder.Property(item => item.SellDetailId).HasDefaultValueSql("NEWSEQUENTIALID()");
        builder.HasIndex(item => new { item.CorporationId, item.WorkOrderDetailId, item.DetailType })
            .IsUnique()
            .HasFilter("[DetailType] = 0");
        builder.HasIndex(item => new { item.CorporationId, item.WorkOrderDetailPartId })
            .IsUnique()
            .HasFilter("[WorkOrderDetailPartId] IS NOT NULL");
        builder.Property(item => item.DetailType).IsRequired();
        builder.Property(item => item.Quantity).HasPrecision(18, 2);
        builder.Property(item => item.TaxRate).HasPrecision(5, 2);
        builder.Property(item => item.UnitPrice).HasPrecision(18, 2);
        builder.Property(item => item.UnitTaxAmount).HasPrecision(18, 2);
        builder.Property(item => item.UnitTotal).HasPrecision(18, 2);
        builder.Property(item => item.SubTotal).HasPrecision(18, 2);
        builder.Property(item => item.TotalTax).HasPrecision(18, 2);
        builder.Property(item => item.Total).HasPrecision(18, 2);

        builder.HasOne(item => item.Corporation)
            .WithMany()
            .HasForeignKey(item => item.CorporationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Sell)
            .WithMany(item => item.SellDetails)
            .HasForeignKey(item => item.SellId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.WorkOrderDetail)
            .WithMany()
            .HasForeignKey(item => item.WorkOrderDetailId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.WorkOrderDetailPart)
            .WithMany()
            .HasForeignKey(item => item.WorkOrderDetailPartId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
