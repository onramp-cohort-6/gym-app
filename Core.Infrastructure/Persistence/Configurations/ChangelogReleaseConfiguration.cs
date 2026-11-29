using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Core.Domain.Changelog;

namespace Core.Infrastructure.Persistence.Configurations;

public sealed class ChangelogReleaseConfiguration : IEntityTypeConfiguration<ChangelogRelease>
{
    public void Configure(EntityTypeBuilder<ChangelogRelease> builder)
    {
        builder.ToTable("ChangelogReleases");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.Version).IsRequired().HasMaxLength(20);
        builder.Property(x => x.ReleasedAt).IsRequired();

        builder.HasIndex(x => x.Version).IsUnique();

        builder.HasMany(x => x.Entries)
            .WithOne(x => x.ChangelogRelease)
            .HasForeignKey(x => x.ChangelogReleaseId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.CreatedBy);
        builder.Property(x => x.UpdatedAt);
        builder.Property(x => x.UpdatedBy);
    }
}
