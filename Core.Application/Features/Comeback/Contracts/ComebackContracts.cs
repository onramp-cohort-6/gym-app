using System.Text.Json.Serialization;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Comeback.Contracts;

/// <summary>State of a Comeback case (ER: <c>ComebackCases.Status</c>).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ComebackCaseStatus>))]
public enum ComebackCaseStatus
{
    PendingApproval,
    Approved,
    Rejected,
    Sent,
    Tracking,
    Returned,
    NotReturned,
}

/// <summary>Which half of an approval a case fell in: Treatment gets the message, Holdout does not.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<StudyGroup>))]
public enum StudyGroup
{
    Treatment,
    Holdout,
}

/// <summary>A rule the daily scan uses to find members who stopped coming.</summary>
public sealed record ComebackRuleDto(
    Guid Id,
    string Name,
    int InactiveDays,
    int MinStreakWeeks,
    int LookbackDays,
    int CooldownDays,
    string MessageTemplate,
    int HoldoutPercent,
    bool IsEnabled);

/// <summary>Body of <c>POST /comeback/rules</c> and <c>PUT /comeback/rules/{id}</c>; a rule is switched off with IsEnabled.</summary>
public sealed record SaveComebackRuleRequest(
    string Name,
    int InactiveDays,
    int MinStreakWeeks,
    int LookbackDays,
    int CooldownDays,
    string MessageTemplate,
    int HoldoutPercent,
    bool IsEnabled);

/// <summary>One detected member. <see cref="StudyGroup"/> is null until the case is approved.</summary>
public sealed record ComebackCaseDto(
    Guid Id,
    MemberRef Member,
    string RuleName,
    DateTimeOffset DetectedAt,
    DateOnly LastCheckInDate,
    int DaysInactive,
    ComebackCaseStatus Status,
    StudyGroup? StudyGroup,
    string? ApprovedByName,
    DateTimeOffset? ApprovedAt,
    DateTimeOffset? TrackingEndsAt,
    bool Returned);

/// <summary>Body of <c>POST /comeback/cases/approve</c>: 1 to 500 cases; Message replaces the rule text for this approval.</summary>
public sealed record ApproveComebackCasesRequest(IReadOnlyList<Guid> CaseIds, string? Message);

/// <summary>How many cases were approved and how they were split.</summary>
public sealed record ComebackApprovalDto(int Approved, int Treatment, int Holdout);

/// <summary>Body of <c>POST /comeback/cases/reject</c>.</summary>
public sealed record RejectComebackCasesRequest(IReadOnlyList<Guid> CaseIds);

/// <summary>How many cases were rejected.</summary>
public sealed record ComebackRejectionDto(int Rejected);

/// <summary>Outcome of one study group. <see cref="ReturnRate"/> is a ratio from 0 to 1 over the 14-day window.</summary>
public sealed record ComebackGroupResultDto(int Total, int Returned, int StillTracking, decimal ReturnRate);

/// <summary>Treatment against holdout, for the cases approved in the chosen range.</summary>
public sealed record ComebackResultsDto(ComebackGroupResultDto Treatment, ComebackGroupResultDto Holdout);
