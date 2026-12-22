using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Core.Domain.Idempotency;

namespace Core.Infrastructure.Persistence.Configurations;

public sealed class IdempotencyRecordConfiguration : IEntityTypeConfiguration<IdempotencyRecord>
{
    public void Configure(EntityTypeBuilder<IdempotencyRecord> builder)
    {
        builder.ToTable("IdempotencyRecords");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.Route).HasMaxLength(300).IsRequired();
        builder.Property(x => x.RequestHash).HasMaxLength(64).IsRequired();
        builder.Property(x => x.ResponseContentType).HasMaxLength(200);
        builder.Property(x => x.State).HasConversion<int>();

        // The lock: one row per (user, gym, route, key); a parallel second insert fails and reads this row instead.
        builder.HasIndex(x => new { x.UserId, x.WorkspaceId, x.Route, x.Key }).IsUnique();

        // The retention purge deletes by expiry.
        builder.HasIndex(x => x.ExpiresAt);
    }
}
