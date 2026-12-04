using System.Text.Json;
using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Platform.Commands.ResetUserMfa;

public sealed class ResetUserMfaCommandHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository,
    IWorkspaceRepository workspaceRepository,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IAssistantGrantRepository assistantGrantRepository,
    IRecoveryCodeRepository recoveryCodeRepository,
    IRefreshTokenRepository refreshTokenRepository,
    ISecurityAlertDispatcher securityAlertDispatcher,
    IActivityLogService activityLogService,
    ILogger<ResetUserMfaCommandHandler> logger) : IRequestHandler<ResetUserMfaCommand, Result>
{
    public async Task<Result> Handle(ResetUserMfaCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var target = await userRepository.GetByIdAsync(request.UserId, cancellationToken);
        if (target is null || target.IsDeleted)
            return Result.Failure(Error.NotFound("User.NotFound", "User not found."));

        // The platform admin's own MFA is never reset through the API (recovery is the owner's
        // direct database access, D1) — not even by the platform admin themselves.
        if (target.IsPlatformAdmin)
            return Result.Failure(Error.Forbidden(
                "Mfa.PlatformAdminResetNotAllowed", "The platform admin's MFA cannot be reset through the API."));

        if (!caller.IsPlatformAdmin)
        {
            // A support user (outside a support session) may reset members of the organisations
            // the platform admin granted them; an organisation admin only through delegation.
            var allowed = (caller.IsAssistant && !caller.IsSupportSession &&
                           await assistantGrantRepository.HasGrantOverMemberAsync(caller.UserId, target.Id, cancellationToken))
                          || await IsDelegatedAdminAsync(caller, target.Id, cancellationToken);
            if (!allowed)
            {
                logger.LogWarning(
                    "ResetUserMfa refused — CallerId={CallerId} TargetId={TargetId}", caller.UserId, target.Id);
                return Result.Failure(Error.Forbidden(
                    "Mfa.ResetNotAllowed", "You are not allowed to reset this user's MFA."));
            }
        }

        target.Mfa.IsTotpMfaEnabled = false;
        target.Mfa.TotpSecretEncrypted = null;
        target.Mfa.TotpEnabledAt = null;
        target.Mfa.IsEmailMfaEnabled = false;
        target.Mfa.IsSmsMfaEnabled = false;
        target.Mfa.IsWhatsAppMfaEnabled = false;
        target.Mfa.IsPushMfaEnabled = false;
        await recoveryCodeRepository.RemoveAllForUserAsync(target.Id, cancellationToken);
        await refreshTokenRepository.RevokeAllForUserAsync(
            target.Id, DateTimeOffset.UtcNow, Core.Domain.Identity.RefreshTokenRevokedReason.UserRevoked, cancellationToken);
        await userRepository.SaveChangesAsync(cancellationToken);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: caller.WorkspaceId,
            entityType: "User",
            entityId: target.Id,
            action: "MfaReset",
            metadata: JsonSerializer.Serialize(new { by = caller.UserId, delegated = !caller.IsPlatformAdmin }),
            cancellationToken: cancellationToken);

        await securityAlertDispatcher.NotifyAsync(target.Id, SecurityAlertType.MfaDisabled, cancellationToken);

        logger.LogWarning("MFA reset — TargetId={TargetId} by CallerId={CallerId}", target.Id, caller.UserId);
        return Result.Success();
    }

    // Organisation admin path: caller is an Admin-level member of a workspace that delegated
    // MFA reset, the target is an active ORDINARY member (role level above 1) of that workspace.
    private async Task<bool> IsDelegatedAdminAsync(CallerContext caller, Guid targetId, CancellationToken ct)
    {
        if (caller.RoleLevel > 1)
            return false;

        var workspace = await workspaceRepository.GetByIdAsync(caller.WorkspaceId, ct);
        if (workspace is null || !workspace.MfaResetDelegated)
            return false;

        var membership = await workspaceMembershipRepository.GetAsync(targetId, caller.WorkspaceId, ct);
        return membership is { IsActive: true } && membership.Role.Level > 1;
    }
}
