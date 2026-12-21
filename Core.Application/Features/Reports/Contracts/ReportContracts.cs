using System.Text.Json.Serialization;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Reports.Contracts;

/// <summary>What a report is about. Reels and stories are Posts.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ReportTargetType>))]
public enum ReportTargetType
{
    Post,
    Comment,
    Message,
}

/// <summary>Why a member reported something.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ReportReason>))]
public enum ReportReason
{
    Spam,
    Harassment,
    Inappropriate,
    Other,
}

/// <summary>State of a report case (ER: <c>ReportCases.Status</c>).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ReportCaseStatus>))]
public enum ReportCaseStatus
{
    Open,
    InReview,
    Resolved,
    Dismissed,
}

/// <summary>Current state of the reported content.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ReportContentStatus>))]
public enum ReportContentStatus
{
    Visible,
    Hidden,
    Deleted,
}

/// <summary>A staff action on a case. <c>Note</c> is in the contract but not yet in ER <c>ModerationActions.Action</c>.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ModerationActionType>))]
public enum ModerationActionType
{
    HideContent,
    RemoveContent,
    RestoreContent,
    WarnMember,
    Dismiss,
    Note,
}

/// <summary>Body of <c>POST /reports</c>.</summary>
public sealed record CreateReportRequest(ReportTargetType TargetType, Guid TargetId, ReportReason Reason, string? Details);

/// <summary>The new report and the case it opened or joined.</summary>
public sealed record ReportCreatedDto(Guid Id, Guid CaseId);

/// <summary>A copy of the reported text taken at report time, and a thumbnail for media.</summary>
public sealed record ReportPreviewDto(string? TextCopy, string? ThumbnailUrl);

/// <summary>One row of <c>GET /report-cases</c>.</summary>
public sealed record ReportCaseRowDto(
    Guid Id,
    ReportTargetType TargetType,
    ReportCaseStatus Status,
    int ReportCount,
    DateTimeOffset FirstReportedAt,
    MemberRef ReportedUser,
    ReportPreviewDto Preview);

/// <summary>The content as it is now.</summary>
public sealed record ReportContentDto(string? Text, string? MediaUrl, string? ThumbnailUrl, ReportContentStatus ContentStatus);

/// <summary>One member's report on the case.</summary>
public sealed record ReportDto(MemberRef Reporter, ReportReason Reason, string? Details, string? ReportedTextCopy, DateTimeOffset CreatedAt);

/// <summary>One staff action taken on the case.</summary>
public sealed record ModerationActionDto(ModerationActionType Action, string ByName, string? Note, DateTimeOffset CreatedAt);

/// <summary>One case: the list fields plus the current content, every report and every action.</summary>
public sealed record ReportCaseDto(
    Guid Id,
    ReportTargetType TargetType,
    ReportCaseStatus Status,
    int ReportCount,
    DateTimeOffset FirstReportedAt,
    MemberRef ReportedUser,
    ReportPreviewDto Preview,
    ReportContentDto Content,
    IReadOnlyList<ReportDto> Reports,
    IReadOnlyList<ModerationActionDto> Actions);

/// <summary>Body of <c>POST /report-cases/{id}/actions</c>.</summary>
public sealed record ReportCaseActionRequest(ModerationActionType Action, string? Note);

/// <summary>The case after an action: its new status and the action that was recorded.</summary>
public sealed record ReportCaseActionResultDto(Guid Id, ReportCaseStatus Status, ModerationActionDto Action);
