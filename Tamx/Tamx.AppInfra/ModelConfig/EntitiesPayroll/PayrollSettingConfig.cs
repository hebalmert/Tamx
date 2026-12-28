using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tamx.Domain.EntitiesPayroll;

namespace Tamx.AppInfra.ModelConfig.EntitiesPayroll;

public class PayrollSettingConfig : IEntityTypeConfiguration<PayrollSetting>
{
    public void Configure(EntityTypeBuilder<PayrollSetting> builder)
    {
        builder.HasKey(x => x.PayrollSettingId);
        builder.Property(x => x.PayrollSettingId).HasDefaultValueSql("NEWSEQUENTIALID()");
        builder.HasIndex(x => x.CorporationId).IsUnique();

        builder.HasOne(x => x.Corporation)
            .WithMany()
            .HasForeignKey(x => x.CorporationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
