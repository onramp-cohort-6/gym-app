using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Core.Domain.Activity;

namespace Core.Infrastructure.Persistence.Configurations;

public sealed class UserActivityGroupConfiguration : IEntityTypeConfiguration<UserActivityGroup>
{
    public void Configure(EntityTypeBuilder<UserActivityGroup> builder)
    {
        builder.ToTable("UserActivityGroups");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasIndex(x => new { x.UserId, x.Date });

        builder.HasMany(x => x.Events)
            .WithOne(x => x.Group)
            .HasForeignKey(x => x.GroupId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
