using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Core.Domain.Notifications;

namespace Core.Infrastructure.Persistence.Configurations;

public sealed class NotificationOutboxMessageConfiguration : IEntityTypeConfiguration<NotificationOutboxMessage>
{
    public void Configure(EntityTypeBuilder<NotificationOutboxMessage> builder)
    {
        builder.ToTable("NotificationOutboxMessages");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.Channel).HasConversion<int>().IsRequired();
        builder.Property(x => x.Recipient).IsRequired().HasMaxLength(64);
        builder.Property(x => x.Body).IsRequired().HasMaxLength(2000);
        builder.Property(x => x.Status).HasConversion<int>().IsRequired();
        builder.Property(x => x.AttemptCount).IsRequired().HasDefaultValue(0);
        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.LastErrorCode).HasMaxLength(50);
        builder.Property(x => x.LastError).HasMaxLength(500);

        builder.HasOne(x => x.Notification)
            .WithMany()
            .HasForeignKey(x => x.NotificationId)
            .OnDelete(DeleteBehavior.Cascade);

        // The dispatcher's "what is due" scan.
        builder.HasIndex(x => new { x.Status, x.NextAttemptAt });
        // Everything queued for one notification (support, tests).
        builder.HasIndex(x => x.NotificationId);
    }
}
