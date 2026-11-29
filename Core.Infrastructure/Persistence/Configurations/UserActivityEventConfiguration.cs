using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Core.Domain.Activity;

namespace Core.Infrastructure.Persistence.Configurations;

public sealed class UserActivityEventConfiguration : IEntityTypeConfiguration<UserActivityEvent>
{
    public void Configure(EntityTypeBuilder<UserActivityEvent> builder)
    {
        builder.ToTable("UserActivityEvents");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Type).IsRequired().HasMaxLength(50);
        builder.Property(x => x.Tags).HasColumnType("jsonb");
        builder.Property(x => x.Files).HasColumnType("jsonb");
        builder.Property(x => x.Ticket).HasMaxLength(200);
        builder.Property(x => x.UserName).HasMaxLength(200);
        builder.Property(x => x.UserImg).HasMaxLength(500);
        builder.Property(x => x.Assignee).HasMaxLength(200);
    }
}
