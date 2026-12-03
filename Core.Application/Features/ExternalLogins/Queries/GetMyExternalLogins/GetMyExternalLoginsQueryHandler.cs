using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.ExternalLogins.Queries.GetMyExternalLogins;

public sealed class GetMyExternalLoginsQueryHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository,
    IExternalLoginRepository externalLoginRepository) : IRequestHandler<GetMyExternalLoginsQuery, Result<ExternalLoginsResponse>>
{
    public async Task<Result<ExternalLoginsResponse>> Handle(GetMyExternalLoginsQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<ExternalLoginsResponse>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var user = await userRepository.GetByIdAsync(caller.UserId, cancellationToken);
        if (user is null)
            return Result<ExternalLoginsResponse>.Failure(Error.NotFound("User.NotFound", "User not found."));

        var logins = await externalLoginRepository.ListByUserAsync(user.Id, cancellationToken);
        return Result<ExternalLoginsResponse>.Success(new ExternalLoginsResponse(
            user.HasLocalPassword,
            // The same rule UnlinkExternalLoginCommandHandler enforces, so the button is never offered in vain.
            user.HasLocalPassword || logins.Count > 1,
            logins.Select(l => new ExternalLoginDto(l.Provider, l.Email, l.CreatedAt)).ToList()));
    }
}
