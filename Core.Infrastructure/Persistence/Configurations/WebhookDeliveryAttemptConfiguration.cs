using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Core.Domain.Webhooks;

namespace Core.Infrastructure.Persistence.Configurations;

public sealed class WebhookDeliveryAttemptConfiguration : IEntityTypeConfiguration<WebhookDeliveryAttempt>
{
    public void Configure(EntityTypeBuilder<WebhookDeliveryAttempt> builder)
    {
        builder.ToTable("WebhookDeliveryAttempts");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.AttemptNumber).IsRequired();
        builder.Property(x => x.AttemptedAt).IsRequired();
        builder.Property(x => x.DurationMs).IsRequired();
        builder.Property(x => x.Error).HasMaxLength(1000);
        builder.Property(x => x.ResponseSnippet).HasMaxLength(2000);

        builder.HasOne(x => x.Delivery)
            .WithMany(d => d.Attempts)
            .HasForeignKey(x => x.WebhookDeliveryId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new { x.WebhookDeliveryId, x.AttemptNumber }).IsUnique();
    }
}
