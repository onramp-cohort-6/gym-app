using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Notifications;
using Core.Application.Features.Gyms.Contracts;
using Core.Domain.Identity;
using Core.Domain.Notifications;

namespace Core.Application.Features.Gyms;

/// <summary>What approve and reject share: one conditional update, the error mapping, the log row and the notice.</summary>
internal static class JoinDecisions
{
    public static async Task<Result<JoinDecisionDto>> DecideAsync(
        ICallerContextService callerContextService,
        IWorkspaceMembershipRepository memberships,
        IActivityLogService activityLog,
        IGymNotifier notifier,
        ILogger logger,
        Guid userId,
        MembershipStatus newStatus,
        string? reason,
        CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess) return Result<JoinDecisionDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;
        var now = DateTimeOffset.UtcNow;
        // Only the session gym's Pending row changes; another gym's user simply has no row here.
        var changed = await memberships.DecideJoinAsync(caller.WorkspaceId, userId, newStatus, caller.UserId, now, cancellationToken);
        if (changed == 0)
        {
            return await memberships.HasAnyAsync(caller.WorkspaceId, userId, cancellationToken)
                ? Result<JoinDecisionDto>.Failure(Error.Conflict("Member.NotPending", "This join request was already decided."))
                : Result<JoinDecisionDto>.Failure(Error.NotFound("Member.NotFound", "Member not found in this gym."));
        }

        await AnnounceAsync(activityLog, notifier, logger, caller, userId, newStatus, reason, cancellationToken);

        return Result<JoinDecisionDto>.Success(new JoinDecisionDto(userId, GymMemberMapping.ToContract(newStatus), now));
    }

    /// <summary>The log row and the notice of a decision. A block rejects with exactly this, so it looks like any rejection.</summary>
    public static async Task AnnounceAsync(
        IActivityLogService activityLog,
        IGymNotifier notifier,
        ILogger logger,
        CallerContext caller,
        Guid userId,
        MembershipStatus newStatus,
        string? reason,
        CancellationToken cancellationToken)
    {
        var approved = newStatus == MembershipStatus.Active;
        await activityLog.LogAsync(
            userId: caller.UserId, workspaceId: caller.WorkspaceId, entityType: "Gym", entityId: caller.WorkspaceId,
            action: approved ? "JoinApproved" : "JoinRejected", metadata: $"{{\"memberId\":\"{userId}\"}}", cancellationToken: cancellationToken);

        // After the save, so nobody is told about a change that was not stored. The reason is text for the member only.
        var body = approved
            ? "Your request to join the gym was approved."
            : string.IsNullOrWhiteSpace(reason) ? "Your request to join the gym was not approved." : $"Your request to join the gym was not approved: {reason.Trim()}";
        await notifier.TryAsync(new GymNotification(
            caller.WorkspaceId, [userId], approved ? NotificationType.Success : NotificationType.Info,
            approved ? "Welcome to the gym" : "Join request update", body, "Gym", caller.WorkspaceId,
            IncludeInactiveMembers: true), logger, "Join decision", cancellationToken);
    }
}
