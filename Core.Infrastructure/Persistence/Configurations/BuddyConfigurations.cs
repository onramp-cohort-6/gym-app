using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pgvector;
using Core.Domain.Ai;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Configurations;

// M11.7-B: buddy matching (ER v4.2, Module 11). Both tables belong to one gym (cascade from Workspaces); links to
// Users use NO ACTION like the other AI tables.

public sealed class MemberProfileVectorConfiguration : IEntityTypeConfiguration<MemberProfileVector>
{
    public void Configure(EntityTypeBuilder<MemberProfileVector> builder)
    {
        builder.ToTable("MemberProfileVectors");
        builder.HasKey(x => new { x.WorkspaceId, x.UserId });
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);

        builder.Property(x => x.ProfileHash).HasMaxLength(64).IsRequired();
        builder.Property(x => x.Embedding).HasColumnType($"vector({KnowledgeChunk.EmbeddingDimensions})").IsRequired().HasConversion(
            v => new Vector(v),
            v => v.ToArray(),
            new ValueComparer<float[]>(
                (a, b) => a!.SequenceEqual(b!),
                v => v.Aggregate(0, (hash, x) => HashCode.Combine(hash, x)),
                v => v.ToArray()));
    }
}

public sealed class BuddySuggestionConfiguration : IEntityTypeConfiguration<BuddySuggestion>
{
    public void Configure(EntityTypeBuilder<BuddySuggestion> builder)
    {
        builder.ToTable("BuddySuggestions", t => t.HasCheckConstraint(
            "CK_BuddySuggestions_NotSelf", "\"UserId\" <> \"SuggestedUserId\""));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.SuggestedUserId).OnDelete(DeleteBehavior.NoAction);

        builder.Property(x => x.Score).HasPrecision(5, 4);
        builder.Property(x => x.Explanation).HasMaxLength(BuddySuggestion.ExplanationMaxLength).IsRequired();
        builder.Property(x => x.SharedFactors).HasColumnType("jsonb").IsRequired().HasDefaultValue("[]");
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired().HasDefaultValue(BuddySuggestionStatus.New);
        builder.Property(x => x.TraceId).HasMaxLength(100);

        // One row per pair: a dismissed one stays as the memory of "not this person", and a parallel generation is refused.
        builder.HasIndex(x => new { x.WorkspaceId, x.UserId, x.SuggestedUserId }).IsUnique();
        // "My current suggestions".
        builder.HasIndex(x => new { x.UserId, x.Status, x.ExpiresAt });
        builder.HasIndex(x => x.SuggestedUserId);
    }
}
