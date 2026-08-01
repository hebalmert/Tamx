using Tamx.Domain.EntitiesBilling;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tamx.AppInfra.ModelConfig.EntitiesBilling;

public class SellConfig : IEntityTypeConfiguration<Sell>
{
    public void Configure(EntityTypeBuilder<Sell> builder)
    {
        builder.HasKey(item => item.SellId);
        builder.Property(item => item.SellId).HasDefaultValueSql("NEWSEQUENTIALID()");
        builder.HasIndex(item => new { item.CorporationId, item.WorkOrderId }).IsUnique();
        builder.HasIndex(item => new { item.CorporationId, item.InvoiceNumber }).IsUnique();
        builder.Property(item => item.SubTotal).HasPrecision(18, 2);
        builder.Property(item => item.TotalTax).HasPrecision(18, 2);
        builder.Property(item => item.Total).HasPrecision(18, 2);

        builder.HasOne(item => item.Corporation)
            .WithMany()
            .HasForeignKey(item => item.CorporationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.WorkOrder)
            .WithMany()
            .HasForeignKey(item => item.WorkOrderId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
