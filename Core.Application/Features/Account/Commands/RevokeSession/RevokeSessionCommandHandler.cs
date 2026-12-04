using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Account.Commands.RevokeSession;

public sealed class RevokeSessionCommandHandler(
    ICallerContextService callerContextService,
    IRefreshTokenRepository refreshTokenRepository) : IRequestHandler<RevokeSessionCommand, Result>
{
    public async Task<Result> Handle(RevokeSessionCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);

        var caller = callerResult.Value!;

        var session = await refreshTokenRepository.GetActiveBySessionIdAsync(caller.UserId, request.SessionId, cancellationToken);
        if (session is null)
            return Result.Failure(Error.NotFound("Session.NotFound", "Session not found."));

        session.RevokedAt = DateTimeOffset.UtcNow;
        session.RevokedReason = Core.Domain.Identity.RefreshTokenRevokedReason.UserRevoked;
        await refreshTokenRepository.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
