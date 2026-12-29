using Core.Domain.Identity;

namespace Core.Application.Common.Authorization;

/// <summary>
/// The one rule for "the" membership of a person in a gym. A person who joined again can hold old Rejected or Left rows
/// next to the current one (ER v4.2), so code that takes "the first row" can act on the wrong one. The current row is
/// the Active one, then the Pending one, then the newest Rejected or Left
/// row, and a Cancelled one (a withdrawn request) only when there is nothing else. <c>WorkspaceMembershipRepository.GetAsync</c> and
/// <c>GymMemberQueryRepository.GetAsync</c> apply the same order in SQL; a test keeps all three equal.
/// </summary>
public static class CurrentMembership
{
    /// <summary>Lower is more current: Active 0, Pending 1, Rejected or Left 2, Cancelled 3.</summary>
    public static int Rank(MembershipStatus status) => status switch
    {
        MembershipStatus.Active => 0,
        MembershipStatus.Pending => 1,
        MembershipStatus.Cancelled => 3,
        _ => 2,
    };

    /// <summary>The current row of <paramref name="userId"/> in <paramref name="rows"/>, or null when there is none.</summary>
    public static WorkspaceMembership? Find(IEnumerable<WorkspaceMembership> rows, Guid userId) =>
        rows.Where(m => m.UserId == userId)
            .OrderBy(m => Rank(m.Status))
            .ThenByDescending(m => m.JoinedAt)
            .FirstOrDefault();

    /// <summary>The people who are members now: the rows with <see cref="MembershipStatus.Active"/>. A suspended or deactivated member keeps this status.</summary>
    public static IEnumerable<WorkspaceMembership> Members(IEnumerable<WorkspaceMembership> rows) =>
        rows.Where(m => m.Status == MembershipStatus.Active);

    /// <summary>True when the row stops a new membership: the person is Active or already waiting. Rejected, Left and Cancelled rows do not.</summary>
    public static bool Blocks(WorkspaceMembership? current) =>
        current is { Status: MembershipStatus.Active or MembershipStatus.Pending };
}
