using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Account.Commands.RevokeOtherSessions;

public sealed class RevokeOtherSessionsCommandHandler(
    ICallerContextService callerContextService,
    IRefreshTokenRepository refreshTokenRepository) : IRequestHandler<RevokeOtherSessionsCommand, Result>
{
    public async Task<Result> Handle(RevokeOtherSessionsCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);

        var caller = callerResult.Value!;

        if (caller.SessionId is null)
        {
            // No "sid" claim on this access token — refuse rather than guess which session
            // is "current" and risk revoking it along with everything else.
            return Result.Failure(Error.Failure("Session.Unknown", "Current session could not be determined."));
        }

        await refreshTokenRepository.RevokeAllForUserExceptSessionAsync(
            caller.UserId, caller.SessionId.Value, DateTimeOffset.UtcNow, cancellationToken);
        await refreshTokenRepository.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
