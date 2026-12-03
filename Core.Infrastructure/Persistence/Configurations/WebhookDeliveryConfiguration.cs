using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Core.Domain.Webhooks;

namespace Core.Infrastructure.Persistence.Configurations;

public sealed class WebhookDeliveryConfiguration : IEntityTypeConfiguration<WebhookDelivery>
{
    public void Configure(EntityTypeBuilder<WebhookDelivery> builder)
    {
        builder.ToTable("WebhookDeliveries");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.EventType).IsRequired().HasMaxLength(100);
        builder.Property(x => x.Payload).IsRequired();
        builder.Property(x => x.Status).HasConversion<int>().IsRequired();
        builder.Property(x => x.IsTest).IsRequired().HasDefaultValue(false);
        builder.Property(x => x.AttemptCount).IsRequired().HasDefaultValue(0);
        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.LastError).HasMaxLength(1000);

        builder.HasOne(x => x.Subscription)
            .WithMany(s => s.Deliveries)
            .HasForeignKey(x => x.WebhookSubscriptionId)
            .OnDelete(DeleteBehavior.Cascade);

        // The delivery list of one endpoint, newest first.
        builder.HasIndex(x => new { x.WebhookSubscriptionId, x.CreatedAt });
        // The dispatcher's "what is due" scan.
        builder.HasIndex(x => new { x.Status, x.NextAttemptAt });
    }
}
