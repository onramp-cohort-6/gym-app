using Core.Domain.Common;

namespace Core.Domain.Moderation;

/// <summary>What a case is about. Reels and stories are posts.</summary>
public enum ReportTargetType
{
    Post = 1,
    Comment = 2,
    Message = 3,
}

/// <summary>Why a member reported something.</summary>
public enum ReportReason
{
    Spam = 1,
    Harassment = 2,
    Inappropriate = 3,
    Other = 4,
}

/// <summary>State of a report case.</summary>
public enum ReportCaseStatus
{
    Open = 1,
    InReview = 2,
    Resolved = 3,
    Dismissed = 4,
}

/// <summary>A staff action on a case.</summary>
public enum ModerationActionType
{
    HideContent = 1,
    RemoveContent = 2,
    RestoreContent = 3,
    WarnMember = 4,
    Dismiss = 5,

    /// <summary>A staff note with no effect on the content (in the API contract, not yet in the ER).</summary>
    Note = 6,
}

/// <summary>
/// One case per reported item. Exactly one of <see cref="PostId"/>, <see cref="CommentId"/> and <see cref="MessageId"/>
/// is set, matching <see cref="TargetType"/> (database check).
/// </summary>
public sealed class ReportCase : AuditableEntity, IGymScoped
{
    public Guid WorkspaceId { get; set; }
    public ReportTargetType TargetType { get; set; }

    /// <summary>Plain id for now: <c>Posts</c> is added by Module 7, which adds the foreign key.</summary>
    public Guid? PostId { get; set; }

    /// <summary>Plain id for now: <c>Comments</c> is added by Module 7, which adds the foreign key.</summary>
    public Guid? CommentId { get; set; }

    public Guid? MessageId { get; set; }

    /// <summary>Owner of the reported content.</summary>
    public Guid ReportedUserId { get; set; }

    public ReportCaseStatus Status { get; set; } = ReportCaseStatus.Open;

    /// <summary>Stored count of reports on the case.</summary>
    public int ReportCount { get; set; }

    public DateTimeOffset FirstReportedAt { get; set; }
    public DateTimeOffset? ResolvedAt { get; set; }
    public Guid? ResolvedByUserId { get; set; }
}

/// <summary>One member's report on a case; a member reports a case once.</summary>
public sealed class Report : AuditableEntity, IGymScoped
{
    public const int DetailsMaxLength = 1000;

    public Guid WorkspaceId { get; set; }
    public Guid CaseId { get; set; }
    public Guid ReporterUserId { get; set; }
    public ReportReason Reason { get; set; }
    public string? Details { get; set; }

    /// <summary>Copy of the reported text when the report was made, kept even if the content changes or is deleted.</summary>
    public string? ReportedTextCopy { get; set; }
}

/// <summary>What staff did on a case.</summary>
public sealed class ModerationAction : AuditableEntity, IGymScoped
{
    public const int NoteMaxLength = 1000;

    public Guid WorkspaceId { get; set; }
    public Guid CaseId { get; set; }
    public Guid ActionByUserId { get; set; }
    public ModerationActionType Action { get; set; }
    public string? Note { get; set; }
}
