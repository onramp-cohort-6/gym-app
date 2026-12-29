using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Gyms;
using Core.Domain.Identity;

namespace Core.Application.Features.Gyms;

/// <summary>
/// What join by code and a directory request share: the new membership row, its profile and the log entry. Both save inside
/// <c>IGymBlockRepository.RunExclusiveAsync</c> and log after it has committed.
/// </summary>
internal static class NewGymMembership
{
    /// <summary>
    /// Saves a new Member row (Pending or Active) with an empty profile. The caller has checked that the person has no
    /// Active or Pending row in the gym. <c>Created</c> is false when a parallel request won; <c>Membership</c> is then
    /// the winner's row (not tracked, null if it is already gone) and nothing was written.
    /// </summary>
    public static async Task<(WorkspaceMembership? Membership, bool Created)> CreateAsync(
        IWorkspaceMembershipRepository memberships,
        IGymRepository gymRepository,
        Guid userId,
        Guid workspaceId,
        bool pending,
        JoinSource source,
        Guid? referredByUserId,
        CancellationToken cancellationToken)
    {
        var membership = new WorkspaceMembership
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            WorkspaceId = workspaceId,
            RoleId = GymDefaults.JoinRoleId,
            Status = pending ? MembershipStatus.Pending : MembershipStatus.Active,
            JoinSource = source,
            IsActive = !pending,
            JoinedAt = DateTimeOffset.UtcNow,
            ReferredByUserId = referredByUserId,
        };
        memberships.Add(membership);

        // A child row carries the same WorkspaceId as its parent.
        gymRepository.Add(new MemberProfile { WorkspaceMembershipId = membership.Id, WorkspaceId = workspaceId });

        // Two joins at once by the same person: the partial unique index lets exactly one row in.
        if (!await memberships.TrySaveNewMembershipAsync(cancellationToken))
            return (await memberships.GetAsync(userId, workspaceId, cancellationToken), false);

        return (membership, true);
    }

    public static Task LogAsync(IActivityLogService activityLog, WorkspaceMembership membership, CancellationToken cancellationToken) =>
        activityLog.LogAsync(
            userId: membership.UserId,
            workspaceId: membership.WorkspaceId,
            entityType: "Gym",
            entityId: membership.WorkspaceId,
            action: "Joined",
            metadata: $"{{\"status\":\"{membership.Status}\",\"source\":\"{membership.JoinSource}\"}}",
            cancellationToken: cancellationToken);
}
