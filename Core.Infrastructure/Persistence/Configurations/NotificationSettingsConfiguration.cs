using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Configurations;

public sealed class NotificationSettingsConfiguration : IEntityTypeConfiguration<NotificationSettings>
{
    public void Configure(EntityTypeBuilder<NotificationSettings> builder)
    {
        builder.ToTable("NotificationSettings");

        // Shared-key one-to-one: UserId is both this table's PK and its FK to Users.Id.
        builder.HasKey(x => x.UserId);

        builder.Property(x => x.Desktop).IsRequired();
        builder.Property(x => x.UnreadMessageBadge).IsRequired();
        builder.Property(x => x.Email).HasColumnType("jsonb").IsRequired();
        builder.Property(x => x.NotifyMeAbout).IsRequired().HasMaxLength(50);
    }
}
