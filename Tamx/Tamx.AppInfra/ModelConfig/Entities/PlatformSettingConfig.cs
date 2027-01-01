using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tamx.Domain.Entities;

namespace Tamx.AppInfra.ModelConfig.Entities;

public class PlatformSettingConfig : IEntityTypeConfiguration<PlatformSetting>
{
    public void Configure(EntityTypeBuilder<PlatformSetting> builder)
    {
        builder.HasKey(x => x.PlatformSettingId);
        builder.Property(x => x.UsdToCop).HasPrecision(18, 2);
    }
}
