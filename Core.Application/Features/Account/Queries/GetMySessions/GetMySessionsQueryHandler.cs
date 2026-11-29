using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Account.Queries.GetMySessions;

public sealed class GetMySessionsQueryHandler(
    ICallerContextService callerContextService,
    IRefreshTokenRepository refreshTokenRepository) : IRequestHandler<GetMySessionsQuery, Result<IReadOnlyList<SessionResponse>>>
{
    public async Task<Result<IReadOnlyList<SessionResponse>>> Handle(GetMySessionsQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<IReadOnlyList<SessionResponse>>.Failure(callerResult.Error);

        var caller = callerResult.Value!;
        var sessions = await refreshTokenRepository.GetActiveByUserIdAsync(caller.UserId, cancellationToken);

        var response = sessions
            .Select(s => new SessionResponse(
                s.SessionId,
                s.IpAddress,
                s.UserAgent,
                s.CreatedAt,
                s.ExpiresAt,
                IsCurrentSession: caller.SessionId.HasValue && s.SessionId == caller.SessionId.Value))
            .ToList();

        return Result<IReadOnlyList<SessionResponse>>.Success(response);
    }
}
