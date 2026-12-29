using FlipFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FlipFlow.Infrastructure.Data.Configurations;

public sealed class AppSettingsConfiguration : IEntityTypeConfiguration<AppSettings>
{
    public void Configure(EntityTypeBuilder<AppSettings> builder)
    {
        builder.ToTable("app_settings", table => table.HasCheckConstraint("CK_app_settings_single_row", "\"Id\" = 1"));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.LmStudioBaseUrl).HasMaxLength(2048);
        builder.Property(x => x.LmStudioModel).HasMaxLength(200);
        builder.Property(x => x.DefaultPickupNote).HasMaxLength(500);
        builder.Property(x => x.Currency).HasMaxLength(3);
        builder.Property(x => x.Locale).HasMaxLength(100);
        builder.HasData(new AppSettings());
    }
}
