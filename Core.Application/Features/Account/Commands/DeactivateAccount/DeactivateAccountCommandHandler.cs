using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Account.Commands.DeactivateAccount;

public sealed class DeactivateAccountCommandHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository,
    IRefreshTokenRepository refreshTokenRepository,
    ISecurityAlertDispatcher securityAlertDispatcher,
    IActivityLogService activityLogService,
    ILogger<DeactivateAccountCommandHandler> logger) : IRequestHandler<DeactivateAccountCommand, Result>
{
    public async Task<Result> Handle(DeactivateAccountCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var user = await userRepository.GetByIdAsync(caller.UserId, cancellationToken);
        if (user is null)
            return Result.Failure(Error.NotFound("User.NotFound", "User not found."));

        // Self-deactivation is the one place the last-platform-admin guard can actually
        // fire: any other path requires a platform-admin caller, who always counts as
        // another active admin. Refuse when this account is the last one standing.
        if (user.IsPlatformAdmin)
        {
            var otherActiveAdmins = await userRepository.CountOtherActivePlatformAdminsAsync(user.Id, cancellationToken);
            var lastAdminViolation = PlatformAdminLastOneRule.RemovalViolation(user, otherActiveAdmins);
            if (lastAdminViolation is not null)
            {
                return Result.Failure(lastAdminViolation);
            }
        }

        user.IsActive = false;
        await refreshTokenRepository.RevokeAllForUserAsync(
            caller.UserId, DateTimeOffset.UtcNow, Core.Domain.Identity.RefreshTokenRevokedReason.Deactivated, cancellationToken);
        await userRepository.SaveChangesAsync(cancellationToken);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: caller.WorkspaceId,
            entityType: "User",
            entityId: caller.UserId,
            action: "AccountDeactivated",
            metadata: null,
            cancellationToken: cancellationToken);

        await securityAlertDispatcher.NotifyAsync(caller.UserId, SecurityAlertType.AccountDeactivated, cancellationToken);

        logger.LogWarning("Account deactivated — UserId={UserId} — all sessions revoked", caller.UserId);
        return Result.Success();
    }
}
