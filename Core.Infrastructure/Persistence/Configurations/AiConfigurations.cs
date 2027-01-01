using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NpgsqlTypes;
using Pgvector;
using Core.Domain.Ai;
using Core.Domain.Bookings;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Domain.Media;

namespace Core.Infrastructure.Persistence.Configurations;

// M11.0-B: knowledge base, assistant, escalations and AI usage (ER v4.2, Module 11). Every table belongs to one gym
// (cascade from Workspaces). Links to Users, media and between these tables use NO ACTION; chunks go with their
// document, and citations with their message or chunk, so a document can be deleted or indexed again.

public sealed class KnowledgeDocumentConfiguration : IEntityTypeConfiguration<KnowledgeDocument>
{
    public void Configure(EntityTypeBuilder<KnowledgeDocument> builder)
    {
        builder.ToTable("KnowledgeDocuments");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<MediaAsset>().WithMany().HasForeignKey(x => x.MediaAssetId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.NoAction);

        builder.Property(x => x.Title).HasMaxLength(KnowledgeDocument.TitleMaxLength).IsRequired();
        builder.Property(x => x.SourceType).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Language).HasMaxLength(2).IsRequired();
        builder.Property(x => x.ContentHash).HasMaxLength(64);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired().HasDefaultValue(KnowledgeStatus.Draft);

        builder.HasIndex(x => new { x.WorkspaceId, x.Status });
    }
}

public sealed class KnowledgeChunkConfiguration : IEntityTypeConfiguration<KnowledgeChunk>
{
    public void Configure(EntityTypeBuilder<KnowledgeChunk> builder)
    {
        builder.ToTable("KnowledgeChunks");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<KnowledgeDocument>().WithMany().HasForeignKey(x => x.DocumentId).OnDelete(DeleteBehavior.Cascade);

        builder.Property(x => x.Content).IsRequired();
        builder.Property(x => x.EmbeddingModel).HasMaxLength(100).IsRequired();

        builder.Property(x => x.Embedding).HasColumnType($"vector({KnowledgeChunk.EmbeddingDimensions})").IsRequired().HasConversion(
            v => new Vector(v),
            v => v.ToArray(),
            new ValueComparer<float[]>(
                (a, b) => a!.SequenceEqual(b!),
                v => v.Aggregate(0, (hash, x) => HashCode.Combine(hash, x)),
                v => v.ToArray()));
        builder.HasIndex(x => x.Embedding).HasMethod("hnsw").HasOperators("vector_cosine_ops");

        // Content is English or Arabic, so the 'simple' configuration: no stemming, no stop words.
        builder.Property<NpgsqlTsVector>("SearchText")
            .HasComputedColumnSql("to_tsvector('simple', \"Content\")", stored: true);
        builder.HasIndex("SearchText").HasMethod("GIN");

        builder.HasIndex(x => new { x.DocumentId, x.ChunkIndex }).IsUnique();
        builder.HasIndex(x => x.WorkspaceId);
    }
}

public sealed class AssistantConversationConfiguration : IEntityTypeConfiguration<AssistantConversation>
{
    public void Configure(EntityTypeBuilder<AssistantConversation> builder)
    {
        builder.ToTable("AssistantConversations");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);

        builder.Property(x => x.Title).HasMaxLength(AssistantConversation.TitleMaxLength).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired().HasDefaultValue(AssistantThreadStatus.Open);

        // A member's own conversations.
        builder.HasIndex(x => new { x.WorkspaceId, x.UserId, x.CreatedAt });
    }
}

public sealed class AssistantMessageConfiguration : IEntityTypeConfiguration<AssistantMessage>
{
    public void Configure(EntityTypeBuilder<AssistantMessage> builder)
    {
        builder.ToTable("AssistantMessages");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<AssistantConversation>().WithMany().HasForeignKey(x => x.ConversationId).OnDelete(DeleteBehavior.NoAction);

        builder.Property(x => x.Role).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Content).IsRequired();
        builder.Property(x => x.TopScore).HasPrecision(9, 6);
        builder.Property(x => x.Model).HasMaxLength(100);
        builder.Property(x => x.TraceId).HasMaxLength(100);

        builder.HasIndex(x => new { x.ConversationId, x.CreatedAt, x.Id });
        builder.HasIndex(x => x.WorkspaceId);
    }
}

public sealed class AssistantCitationConfiguration : IEntityTypeConfiguration<AssistantCitation>
{
    public void Configure(EntityTypeBuilder<AssistantCitation> builder)
    {
        builder.ToTable("AssistantCitations");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<AssistantMessage>().WithMany().HasForeignKey(x => x.MessageId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<KnowledgeChunk>().WithMany().HasForeignKey(x => x.ChunkId).OnDelete(DeleteBehavior.Cascade);

        builder.Property(x => x.Score).HasPrecision(9, 6);

        builder.HasIndex(x => new { x.MessageId, x.Rank }).IsUnique();
        builder.HasIndex(x => x.WorkspaceId);
    }
}

public sealed class EscalationRequestConfiguration : IEntityTypeConfiguration<EscalationRequest>
{
    public void Configure(EntityTypeBuilder<EscalationRequest> builder)
    {
        builder.ToTable("EscalationRequests");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<AssistantConversation>().WithMany().HasForeignKey(x => x.ConversationId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.RequestedByUserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.AssignedToUserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<AssistantMessage>().WithMany().HasForeignKey(x => x.QuestionMessageId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<AssistantMessage>().WithOne().HasForeignKey<EscalationRequest>(x => x.AnswerMessageId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Property(x => x.Reason).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired().HasDefaultValue(EscalationState.Open);

        // One open escalation per conversation (409 Escalation.AlreadyOpen).
        builder.HasIndex(x => x.ConversationId).IsUnique().HasFilter("\"Status\" = 'Open'");
        // The staff queue.
        builder.HasIndex(x => new { x.WorkspaceId, x.Status, x.CreatedAt });
    }
}

public sealed class AiUsageLogConfiguration : IEntityTypeConfiguration<AiUsageLog>
{
    public void Configure(EntityTypeBuilder<AiUsageLog> builder)
    {
        builder.ToTable("AiUsageLogs");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);

        builder.Property(x => x.Feature).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Model).HasMaxLength(100).IsRequired();
        // One call costs a fraction of a cent, so more decimals than the money columns.
        builder.Property(x => x.CostUsd).HasPrecision(18, 8);
        builder.Property(x => x.TraceId).HasMaxLength(100);

        builder.HasIndex(x => new { x.WorkspaceId, x.CreatedAt });
    }
}

public sealed class CoachPlanConfiguration : IEntityTypeConfiguration<CoachPlan>
{
    public void Configure(EntityTypeBuilder<CoachPlan> builder)
    {
        builder.ToTable("CoachPlans");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);

        builder.Property(x => x.Goal).HasMaxLength(CoachPlan.GoalMaxLength).IsRequired();
        builder.Property(x => x.Summary).HasMaxLength(CoachPlan.SummaryMaxLength).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired().HasDefaultValue(CoachPlanState.Draft);
        builder.Property(x => x.TraceId).HasMaxLength(100);

        // A member's own plans.
        builder.HasIndex(x => new { x.WorkspaceId, x.UserId, x.CreatedAt });
    }
}

public sealed class CoachPlanItemConfiguration : IEntityTypeConfiguration<CoachPlanItem>
{
    public void Configure(EntityTypeBuilder<CoachPlanItem> builder)
    {
        builder.ToTable("CoachPlanItems");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<CoachPlan>().WithMany().HasForeignKey(x => x.PlanId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Service>().WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<Session>().WithMany().HasForeignKey(x => x.SessionId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<Booking>().WithMany().HasForeignKey(x => x.BookingId).OnDelete(DeleteBehavior.NoAction);

        builder.Property(x => x.Note).HasMaxLength(CoachPlanItem.NoteMaxLength).IsRequired();

        builder.HasIndex(x => new { x.PlanId, x.SortOrder });
        builder.HasIndex(x => x.WorkspaceId);
    }
}
