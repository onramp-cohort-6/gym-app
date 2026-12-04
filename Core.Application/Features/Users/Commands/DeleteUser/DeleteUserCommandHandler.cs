using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Users.Commands.DeleteUser;

public sealed class DeleteUserCommandHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository,
    IUserLookupService userLookupService,
    IUserScopeAuthorizer userScopeAuthorizer,
    IActivityLogService activityLogService,
    ILogger<DeleteUserCommandHandler> logger) : IRequestHandler<DeleteUserCommand, Result>
{
    public async Task<Result> Handle(DeleteUserCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var targetUserResult = await userLookupService.GetByIdWithRoleOrNotFoundAsync(request.UserId, cancellationToken);
        if (!targetUserResult.IsSuccess)
        {
            return Result.Failure(targetUserResult.Error);
        }

        var targetUser = targetUserResult.Value!;

        if (caller.UserId == targetUser.Id)
        {
            return Result.Failure(Error.Forbidden("Users.CannotDeleteSelf", "You cannot delete yourself."));
        }

        var canManage = await userScopeAuthorizer.EnsureCanManageUserAsync(caller, targetUser, cancellationToken);
        if (!canManage.IsSuccess)
        {
            return canManage;
        }

        // The last-active-platform-admin invariant — a platform admin may delete another
        // platform admin, but never the final one (PlatformAdminLastOneRule).
        if (targetUser.IsPlatformAdmin)
        {
            var otherActiveAdmins = await userRepository.CountOtherActivePlatformAdminsAsync(targetUser.Id, cancellationToken);
            var lastAdminViolation = PlatformAdminLastOneRule.RemovalViolation(targetUser, otherActiveAdmins);
            if (lastAdminViolation is not null)
            {
                return Result.Failure(lastAdminViolation);
            }
        }

        targetUser.IsDeleted = true;
        targetUser.IsActive = false;
        await userRepository.SaveChangesAsync(cancellationToken);

        // A deleted account must not keep holding a confirmed phone number (unique, and a sign-in identifier).
        await userRepository.ClearPhoneConfirmationsAsync(targetUser.Id, cancellationToken);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: caller.WorkspaceId,
            entityType: "User",
            entityId: targetUser.Id,
            action: "Deleted",
            metadata: null,
            cancellationToken: cancellationToken);

        logger.LogInformation(
            "User deleted — UserId={UserId} Email={Email} by CallerUserId={CallerId}",
            targetUser.Id, targetUser.Email, caller.UserId);

        return Result.Success();
    }
}
