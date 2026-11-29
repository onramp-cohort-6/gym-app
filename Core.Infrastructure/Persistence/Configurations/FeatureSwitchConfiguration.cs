using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Core.Domain.Features;

namespace Core.Infrastructure.Persistence.Configurations;

public sealed class FeatureSwitchConfiguration : IEntityTypeConfiguration<FeatureSwitch>
{
    public void Configure(EntityTypeBuilder<FeatureSwitch> builder)
    {
        builder.ToTable("FeatureSwitches");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.Key).HasMaxLength(64).IsRequired();
        builder.Property(x => x.Level).IsRequired();
        builder.Property(x => x.ScopeId).IsRequired();
        builder.Property(x => x.Enabled).IsRequired();
        builder.Property(x => x.UpdatedAt).IsRequired();

        // One explicit row per feature, per level, per scope.
        builder.HasIndex(x => new { x.Key, x.Level, x.ScopeId }).IsUnique();
    }
}
