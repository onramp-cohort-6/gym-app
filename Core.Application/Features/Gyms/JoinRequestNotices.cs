using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;
using Core.Domain.Notifications;

namespace Core.Application.Features.Gyms;

/// <summary>Tells the gym's staff that a new join is waiting: a directory request or a code join that needs approval.</summary>
internal static class JoinRequestNotices
{
    /// <summary>
    /// Call once for a new Pending row, after it is committed. The recipients are the active members of that gym who can decide
    /// on it (<c>checkin.manage</c>). The text holds only the name the Join requests list shows. A failure is logged and
    /// swallowed: the request is already saved, and a retry would not send again.
    /// </summary>
    public static async Task TellStaffAsync(
        IGymRepository gymRepository,
        IUserRepository users,
        IGymNotifier notifier,
        ILogger logger,
        WorkspaceMembership request)
    {
        try
        {
            // Not the request's token: a dropped connection must not leave the staff untold.
            var staff = await gymRepository.GetActiveMemberIdsWithPermissionAsync(
                request.WorkspaceId, PermissionCatalog.Names.CheckInManage, CancellationToken.None);
            var recipients = staff.Where(id => id != request.UserId).ToList();
            if (recipients.Count == 0)
                return;

            var requester = await users.GetByIdAsync(request.UserId, CancellationToken.None);
            var name = GymMemberMapping.DisplayName(requester?.FirstName, requester?.LastName, requester?.Username);
            await notifier.NotifyAsync(new GymNotification(
                request.WorkspaceId, recipients, NotificationType.Info, "New join request",
                $"{(name.Length > 0 ? name : "Someone")} asked to join the gym.", "JoinRequest", request.Id), CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Join request {MembershipId} was saved but the staff could not be notified", request.Id);
        }
    }
}
