using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Users.Commands.ResetPassword;

public sealed class ResetPasswordCommandHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository,
    IUserLookupService userLookupService,
    IUserScopeAuthorizer userScopeAuthorizer,
    IPasswordHasher passwordHasher,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IActivityLogService activityLogService,
    ILogger<ResetPasswordCommandHandler> logger) : IRequestHandler<ResetPasswordCommand, Result>
{
    public async Task<Result> Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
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

        var canManage = await userScopeAuthorizer.EnsureCanManageUserAsync(caller, targetUser, cancellationToken);
        if (!canManage.IsSuccess)
        {
            return canManage;
        }

        targetUser.PasswordHash = passwordHasher.HashPassword(request.NewPassword);
        targetUser.HasLocalPassword = true;
        targetUser.PasswordChangedAt = DateTimeOffset.UtcNow;
        // D8: a reset by an admin means the admin knows the new password: the user must choose
        // their own at next sign-in when they belong to a Managed organisation.
        targetUser.MustChangePassword = await workspaceMembershipRepository
            .HasActiveMembershipInManagedWorkspaceAsync(targetUser.Id, cancellationToken);
        await userRepository.SaveChangesAsync(cancellationToken);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: caller.WorkspaceId,
            entityType: "Auth",
            entityId: targetUser.Id,
            action: "PasswordReset",
            metadata: null,
            cancellationToken: cancellationToken);

        logger.LogInformation(
            "Password reset — UserId={UserId} by CallerUserId={CallerId}",
            request.UserId, caller.UserId);

        return Result.Success();
    }
}
