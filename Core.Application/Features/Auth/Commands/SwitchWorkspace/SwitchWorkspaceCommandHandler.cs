using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Auth.Queries.Login;

namespace Core.Application.Features.Auth.Commands.SwitchWorkspace;

public sealed class SwitchWorkspaceCommandHandler(
    ITokenIssuanceService tokenIssuanceService,
    ITokenHasher tokenHasher,
    IRefreshTokenRepository refreshTokenRepository,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    ICurrentUserService currentUserService,
    ILogger<SwitchWorkspaceCommandHandler> logger) : IRequestHandler<SwitchWorkspaceCommand, Result<AuthTokenResponse>>
{
    public async Task<Result<AuthTokenResponse>> Handle(SwitchWorkspaceCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            logger.LogWarning("Workspace switch rejected — refresh token is empty");
            return Result<AuthTokenResponse>.Failure(Error.Unauthorized("Auth.InvalidRefreshToken", "Invalid refresh token."));
        }

        var hash = tokenHasher.Hash(request.RefreshToken);
        var stored = await refreshTokenRepository.GetByTokenHashAsync(hash, cancellationToken);
        if (stored is null || stored.IsRevoked || stored.IsExpired)
        {
            logger.LogWarning("Workspace switch rejected — invalid, revoked, or expired refresh token");
            return Result<AuthTokenResponse>.Failure(Error.Unauthorized("Auth.InvalidRefreshToken", "Invalid refresh token."));
        }

        if (stored.User.IsDeleted || !stored.User.IsActive)
        {
            logger.LogWarning("Workspace switch rejected — UserId={UserId} is deleted or inactive", stored.UserId);
            return Result<AuthTokenResponse>.Failure(Error.Unauthorized("Auth.RefreshTokenUserInactive", "User is inactive or deleted."));
        }

        var membership = await workspaceMembershipRepository.GetAsync(stored.UserId, request.WorkspaceId, cancellationToken);
        if (membership is null || !membership.IsActive)
        {
            logger.LogWarning(
                "Workspace switch denied — UserId={UserId} has no active membership in WorkspaceId={WorkspaceId}",
                stored.UserId, request.WorkspaceId);
            return Result<AuthTokenResponse>.Failure(
                Error.Forbidden("Auth.NoMembership", "You don't have access to that workspace."));
        }

        if (!membership.Workspace.IsUsable)
        {
            logger.LogWarning(
                "Workspace switch denied — WorkspaceId={WorkspaceId} is deactivated", request.WorkspaceId);
            return Result<AuthTokenResponse>.Failure(
                Error.Forbidden("Auth.WorkspaceDeactivated", "This workspace has been deactivated."));
        }

        // The session's workspace moves to the chosen membership: the rotated token records it
        // in RefreshToken.CurrentWorkspaceId (carried forward on every later refresh), and the
        // new access token is minted from the membership's role. CallerContextService re-derives
        // role/permissions from the membership in the token's workspace on every request, so the
        // switch takes effect with the new pair — no waiting for token expiry.
        stored.User.LastWorkspaceId = membership.WorkspaceId;

        // Rotate — same "current session, new token pair" pattern RefreshCommandHandler uses.
        stored.RevokedAt = DateTimeOffset.UtcNow;
        stored.RevokedReason = Core.Domain.Identity.RefreshTokenRevokedReason.RotatedOut;

        var response = await tokenIssuanceService.IssueAsync(
            stored.User,
            membership.WorkspaceId,
            sessionId: stored.SessionId,
            ipAddress: currentUserService.IpAddress,
            userAgent: currentUserService.UserAgent,
            cancellationToken: cancellationToken);

        await refreshTokenRepository.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Workspace switched — UserId={UserId} WorkspaceId={WorkspaceId}", stored.UserId, request.WorkspaceId);
        return Result<AuthTokenResponse>.Success(response);
    }
}
