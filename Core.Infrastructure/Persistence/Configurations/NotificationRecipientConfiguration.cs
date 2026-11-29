using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Core.Domain.Notifications;

namespace Core.Infrastructure.Persistence.Configurations;

public sealed class NotificationRecipientConfiguration : IEntityTypeConfiguration<NotificationRecipient>
{
    public void Configure(EntityTypeBuilder<NotificationRecipient> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.RecipientType).IsRequired();
        builder.Property(x => x.RecipientId).IsRequired();

        builder.HasIndex(x => new { x.NotificationId, x.RecipientType, x.RecipientId }).IsUnique();
    }
}
