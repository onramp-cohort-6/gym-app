using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Application.Features.Users.Commands.RestoreUser;

public sealed class RestoreUserCommandHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository,
    IUserScopeAuthorizer userScopeAuthorizer,
    IActivityLogService activityLogService,
    ILogger<RestoreUserCommandHandler> logger) : IRequestHandler<RestoreUserCommand, Result>
{
    public async Task<Result> Handle(RestoreUserCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        // Bypass IUserLookupService here — it treats IsDeleted users as NotFound by design,
        // but restoring a soft-deleted user is exactly the case we need to look up.
        var targetUser = await userRepository.GetByIdWithRoleAsync(request.UserId, cancellationToken);
        if (targetUser is null)
        {
            return Result.Failure(Error.NotFound("Users.NotFound", "User not found."));
        }

        if (!targetUser.IsDeleted)
        {
            return Result.Failure(Error.Conflict("Users.NotDeleted", "User is not deleted."));
        }

        var canManage = await userScopeAuthorizer.EnsureCanManageUserAsync(caller, targetUser, cancellationToken);
        if (!canManage.IsSuccess)
        {
            return canManage;
        }

        // A deleted user freed their name; refuse the restore if someone else holds it now.
        if (targetUser.Username is not null
            && await userRepository.IsUsernameTakenAsync(targetUser.Username, targetUser.Id, cancellationToken))
        {
            return Result.Failure(Error.Conflict(
                UsernameRules.TakenCode, "This user's username is now used by another account, so the user cannot be restored."));
        }

        targetUser.IsDeleted = false;
        targetUser.IsActive = true;
        var saved = await userRepository.SaveChangesAsUsernameResultAsync(targetUser.Username, cancellationToken);
        if (!saved.IsSuccess)
            return saved;

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: caller.WorkspaceId,
            entityType: "User",
            entityId: targetUser.Id,
            action: "Restored",
            metadata: null,
            cancellationToken: cancellationToken);

        logger.LogInformation(
            "User restored — UserId={UserId} Email={Email} by CallerUserId={CallerId}",
            targetUser.Id, targetUser.Email, caller.UserId);

        return Result.Success();
    }
}
