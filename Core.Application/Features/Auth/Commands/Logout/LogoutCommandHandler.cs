using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Auth.Commands.Logout;

public sealed class LogoutCommandHandler(
    ITokenHasher tokenHasher,
    IRefreshTokenRepository refreshTokenRepository,
    IActivityLogService activityLogService,
    ILogger<LogoutCommandHandler> logger) : IRequestHandler<LogoutCommand, Result>
{
    public async Task<Result> Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            logger.LogWarning("Logout rejected — refresh token is empty");
            return Result.Failure(Error.Unauthorized("Auth.InvalidRefreshToken", "Invalid refresh token."));
        }

        var hash = tokenHasher.Hash(request.RefreshToken);
        var stored = await refreshTokenRepository.GetByTokenHashAsync(hash, cancellationToken);

        if (stored is null)
        {
            logger.LogWarning("Logout rejected — token hash not found in store");
            return Result.Failure(Error.Unauthorized("Auth.InvalidRefreshToken", "Invalid refresh token."));
        }

        if (!stored.IsRevoked)
        {
            stored.RevokedAt = DateTimeOffset.UtcNow;
            stored.RevokedReason = Core.Domain.Identity.RefreshTokenRevokedReason.UserRevoked;
            await refreshTokenRepository.SaveChangesAsync(cancellationToken);
        }

        logger.LogInformation("User logged out — UserId={UserId}", stored.UserId);

        await activityLogService.LogAsync(
            userId: stored.UserId,
            workspaceId: null,
            entityType: "Auth",
            entityId: Guid.Empty,
            action: "LoggedOut",
            metadata: null,
            cancellationToken: cancellationToken);

        return Result.Success();
    }
}
