using Core.Application.Common.Paging;
using Core.Domain.Comeback;

namespace Core.Application.Common.Interfaces.Repositories;

/// <summary>One case with the names the staff screen shows.</summary>
public sealed record ComebackCaseRow(
    ComebackCase Case, string RuleName, string? FirstName, string? LastName, string? Username, string? AvatarUrl,
    string? ApproverFirstName, string? ApproverLastName, string? ApproverUsername);

/// <summary>A member the scan may look at: the newest accepted check-in day.</summary>
public sealed record InactiveMember(Guid UserId, DateOnly LastCheckIn);

/// <summary>Comeback rules and cases of the session gym. Every read is subject to the tenancy filter.</summary>
public interface IComebackRepository
{
    Task<List<ComebackRule>> ListRulesAsync(CancellationToken cancellationToken = default);

    /// <summary>Tracked, or null.</summary>
    Task<ComebackRule?> GetRuleAsync(Guid id, CancellationToken cancellationToken = default);

    void Add(ComebackRule rule);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>Newest first.</summary>
    Task<(List<ComebackCaseRow> Items, int TotalCount)> ListCasesAsync(
        ComebackCaseStatus? status, Guid? ruleId, PageRequest page, CancellationToken cancellationToken = default);

    /// <summary>
    /// Active members (the gym's Member role, an active account) whose newest accepted check-in is on or before
    /// <paramref name="onOrBefore"/>, without an open case.
    /// </summary>
    Task<List<InactiveMember>> ListInactiveMembersAsync(Guid workspaceId, DateOnly onOrBefore, CancellationToken cancellationToken = default);

    /// <summary>Accepted check-in days of these members from <paramref name="from"/> on.</summary>
    Task<ILookup<Guid, DateOnly>> ListCheckInDaysAsync(IReadOnlyCollection<Guid> userIds, DateOnly from, CancellationToken cancellationToken = default);

    /// <summary>Newest detection per member, for the cooldown.</summary>
    Task<Dictionary<Guid, DateTimeOffset>> ListLastDetectionsAsync(IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken = default);

    /// <summary>Saves one new case. False when the member got an open case in the meantime (unique index).</summary>
    Task<bool> TryAddCaseAsync(ComebackCase comebackCase, CancellationToken cancellationToken = default);

    /// <summary>Cases still waiting for approval whose member has checked in since detection become Returned. Returns how many.</summary>
    Task<int> ClosePendingReturnsAsync(CancellationToken cancellationToken = default);

    /// <summary>Ids of the usable gyms that have a time zone and at least one enabled rule. Cross-gym: bypasses the tenancy filter.</summary>
    Task<List<Guid>> ListGymsWithRulesAsync(CancellationToken cancellationToken = default);
}
