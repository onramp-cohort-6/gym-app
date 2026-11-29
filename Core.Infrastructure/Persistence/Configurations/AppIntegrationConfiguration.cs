using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Configurations;

public sealed class AppIntegrationConfiguration : IEntityTypeConfiguration<AppIntegration>
{
    public void Configure(EntityTypeBuilder<AppIntegration> builder)
    {
        builder.ToTable("AppIntegrations");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.Code).IsRequired().HasMaxLength(100);
        builder.HasIndex(x => x.Code).IsUnique();

        builder.Property(x => x.Name).IsRequired().HasMaxLength(200);
        builder.Property(x => x.Description).IsRequired().HasMaxLength(1000);
        builder.Property(x => x.Category).IsRequired().HasMaxLength(100);
        builder.Property(x => x.Img).HasMaxLength(500);
        builder.Property(x => x.IsEnabled).IsRequired();
        builder.Property(x => x.SettingsSchemaJson).HasColumnType("jsonb");
        builder.Property(x => x.SettingsJson).HasColumnType("jsonb");

        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.CreatedBy);
        builder.Property(x => x.UpdatedAt);
        builder.Property(x => x.UpdatedBy);
    }
}
