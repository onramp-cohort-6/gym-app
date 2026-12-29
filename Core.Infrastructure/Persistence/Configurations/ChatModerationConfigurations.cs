using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Core.Domain.Chat;
using Core.Domain.Identity;
using Core.Domain.Moderation;
using Core.Domain.Social;

namespace Core.Infrastructure.Persistence.Configurations;

// M8.0-B: chat (ER v4.2, Module 8, without train together) and reports and moderation (Module 9).
// Every table belongs to one gym (cascade from Workspaces). Links to Users and between these tables use
// NO ACTION so history is never deleted by accident; a gym delete still cascades.

public sealed class ConversationConfiguration : IEntityTypeConfiguration<Conversation>
{
    public void Configure(EntityTypeBuilder<Conversation> builder)
    {
        builder.ToTable("Conversations", t => t.HasCheckConstraint(
            "CK_Conversations_DirectKey", "(\"Type\" = 'Direct') = (\"DirectKey\" IS NOT NULL)"));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);

        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired().HasDefaultValue(ConversationStatus.Open);
        builder.Property(x => x.Name).HasMaxLength(Conversation.NameMaxLength);
        builder.Property(x => x.DirectKey).HasMaxLength(Conversation.DirectKeyMaxLength);

        // One direct chat per pair of members in a gym, and one General channel per gym.
        builder.HasIndex(x => new { x.WorkspaceId, x.DirectKey }).IsUnique().HasFilter("\"DirectKey\" IS NOT NULL");
        builder.HasIndex(x => x.WorkspaceId).IsUnique().HasFilter("\"Type\" = 'GymChannel'")
            .HasDatabaseName("IX_Conversations_WorkspaceId_GymChannel");
    }
}

public sealed class ConversationParticipantConfiguration : IEntityTypeConfiguration<ConversationParticipant>
{
    public void Configure(EntityTypeBuilder<ConversationParticipant> builder)
    {
        builder.ToTable("ConversationParticipants");
        builder.HasKey(x => new { x.ConversationId, x.UserId });
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Conversation>().WithMany().HasForeignKey(x => x.ConversationId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);

        // "My chats" in the session gym.
        builder.HasIndex(x => new { x.UserId, x.WorkspaceId });
        builder.HasIndex(x => x.WorkspaceId);
    }
}

public sealed class MessageConfiguration : IEntityTypeConfiguration<Message>
{
    public void Configure(EntityTypeBuilder<Message> builder)
    {
        builder.ToTable("Messages");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Conversation>().WithMany().HasForeignKey(x => x.ConversationId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.SenderUserId).OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<Post>().WithMany().HasForeignKey(x => x.ReplyToStoryId).OnDelete(DeleteBehavior.NoAction);

        builder.Property(x => x.Body).IsRequired().HasMaxLength(Message.BodyMaxLength);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired().HasDefaultValue(MessageStatus.Sent);

        // A chat page reads the newest messages of one conversation.
        builder.HasIndex(x => new { x.ConversationId, x.SentAt });
        builder.HasIndex(x => x.WorkspaceId);
    }
}

public sealed class ReportCaseConfiguration : IEntityTypeConfiguration<ReportCase>
{
    public void Configure(EntityTypeBuilder<ReportCase> builder)
    {
        builder.ToTable("ReportCases", t =>
        {
            t.HasCheckConstraint("CK_ReportCases_Target",
                "num_nonnulls(\"PostId\", \"CommentId\", \"MessageId\") = 1 AND " +
                "((\"TargetType\" = 'Post' AND \"PostId\" IS NOT NULL) OR " +
                "(\"TargetType\" = 'Comment' AND \"CommentId\" IS NOT NULL) OR " +
                "(\"TargetType\" = 'Message' AND \"MessageId\" IS NOT NULL))");
            t.HasCheckConstraint("CK_ReportCases_ReportCount", "\"ReportCount\" >= 0");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Post>().WithMany().HasForeignKey(x => x.PostId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<Comment>().WithMany().HasForeignKey(x => x.CommentId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<Message>().WithMany().HasForeignKey(x => x.MessageId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.ReportedUserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.ResolvedByUserId).OnDelete(DeleteBehavior.NoAction);

        builder.Property(x => x.TargetType).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired().HasDefaultValue(ReportCaseStatus.Open);
        builder.Property(x => x.ReportCount).IsRequired().HasDefaultValue(0);

        // One case per reported item.
        builder.HasIndex(x => x.PostId).IsUnique().HasFilter("\"PostId\" IS NOT NULL");
        builder.HasIndex(x => x.CommentId).IsUnique().HasFilter("\"CommentId\" IS NOT NULL");
        builder.HasIndex(x => x.MessageId).IsUnique().HasFilter("\"MessageId\" IS NOT NULL");
        // The staff queue lists a gym's cases by status, oldest first.
        builder.HasIndex(x => new { x.WorkspaceId, x.Status, x.FirstReportedAt });
    }
}

public sealed class ReportConfiguration : IEntityTypeConfiguration<Report>
{
    public void Configure(EntityTypeBuilder<Report> builder)
    {
        builder.ToTable("Reports");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ReportCase>().WithMany().HasForeignKey(x => x.CaseId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.ReporterUserId).OnDelete(DeleteBehavior.NoAction);

        builder.Property(x => x.Reason).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Details).HasMaxLength(Report.DetailsMaxLength);

        builder.HasIndex(x => new { x.CaseId, x.ReporterUserId }).IsUnique();
        builder.HasIndex(x => x.WorkspaceId);
    }
}

public sealed class ModerationActionConfiguration : IEntityTypeConfiguration<ModerationAction>
{
    public void Configure(EntityTypeBuilder<ModerationAction> builder)
    {
        builder.ToTable("ModerationActions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ReportCase>().WithMany().HasForeignKey(x => x.CaseId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.ActionByUserId).OnDelete(DeleteBehavior.NoAction);

        builder.Property(x => x.Action).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Note).HasMaxLength(ModerationAction.NoteMaxLength);

        builder.HasIndex(x => new { x.CaseId, x.CreatedAt });
        builder.HasIndex(x => x.WorkspaceId);
    }
}

// M8.3-B: train together (ER v4.2, Module 8).

public sealed class TrainTogetherRequestConfiguration : IEntityTypeConfiguration<TrainTogetherRequest>
{
    public void Configure(EntityTypeBuilder<TrainTogetherRequest> builder)
    {
        builder.ToTable("TrainTogetherRequests", t => t.HasCheckConstraint(
            "CK_TrainTogetherRequests_NotSelf", "\"RequesterUserId\" <> \"TargetUserId\""));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.RequesterUserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.TargetUserId).OnDelete(DeleteBehavior.NoAction);

        builder.Property(x => x.Message).HasMaxLength(TrainTogetherRequest.MessageMaxLength);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired().HasDefaultValue(TrainTogetherStatus.Pending);

        // One open request per pair and direction; a lost race on send becomes the 409 Partner.RequestPending.
        builder.HasIndex(x => new { x.WorkspaceId, x.RequesterUserId, x.TargetUserId }).IsUnique()
            .HasFilter("\"Status\" = 'Pending'").HasDatabaseName("IX_TrainTogetherRequests_OpenPair");
        // "My incoming requests" and the partner search state.
        builder.HasIndex(x => new { x.TargetUserId, x.WorkspaceId, x.Status });
        builder.HasIndex(x => new { x.RequesterUserId, x.WorkspaceId, x.Status });
    }
}

public sealed class PartnershipConfiguration : IEntityTypeConfiguration<Partnership>
{
    public void Configure(EntityTypeBuilder<Partnership> builder)
    {
        builder.ToTable("Partnerships", t => t.HasCheckConstraint("CK_Partnerships_Ordered", "\"UserAId\" < \"UserBId\""));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<TrainTogetherRequest>().WithOne().HasForeignKey<Partnership>(x => x.RequestId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<Conversation>().WithOne().HasForeignKey<Partnership>(x => x.ConversationId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserAId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserBId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.EndedByUserId).OnDelete(DeleteBehavior.NoAction);

        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired().HasDefaultValue(PartnershipState.Active);

        // One active partnership per pair; ended ones stay as history.
        builder.HasIndex(x => new { x.WorkspaceId, x.UserAId, x.UserBId }).IsUnique()
            .HasFilter("\"Status\" = 'Active'").HasDatabaseName("IX_Partnerships_ActivePair");
        builder.HasIndex(x => x.UserAId);
        builder.HasIndex(x => x.UserBId);
    }
}
