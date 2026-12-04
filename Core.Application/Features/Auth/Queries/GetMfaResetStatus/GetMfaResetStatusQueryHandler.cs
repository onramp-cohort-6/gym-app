using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Application.Features.Auth.Queries.GetMfaResetStatus;

public sealed class GetMfaResetStatusQueryHandler(
    IMfaResetRequestRepository requests,
    ITokenHasher tokenHasher) : IRequestHandler<GetMfaResetStatusQuery, Result<MfaResetStatusResponse>>
{
    public async Task<Result<MfaResetStatusResponse>> Handle(GetMfaResetStatusQuery query, CancellationToken cancellationToken)
    {
        var request = await requests.GetByTokenHashAsync(tokenHasher.Hash(query.Token!.Trim()), cancellationToken);
        if (request is null)
            return Result<MfaResetStatusResponse>.Failure(Error.Unauthorized("MfaReset.InvalidToken", "This cancel link is invalid."));

        return Result<MfaResetStatusResponse>.Success(new MfaResetStatusResponse(
            request.Status.ToString(),
            request.CreatedAt,
            request.CompletesAt,
            request.ResolvedAt,
            request.Status == MfaResetRequestStatus.Pending));
    }
}
