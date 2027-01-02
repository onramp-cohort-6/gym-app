using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.CheckIn.Contracts;

namespace Core.Application.Features.CheckIn.Queries.GetJoinCode;

public sealed class GetJoinCodeQueryHandler(
    ICallerContextService callerContextService,
    IGymRepository gymRepository) : IRequestHandler<GetJoinCodeQuery, Result<JoinCodeDto>>
{
    public async Task<Result<JoinCodeDto>> Handle(GetJoinCodeQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<JoinCodeDto>.Failure(callerResult.Error);

        var settings = await gymRepository.GetSettingsAsync(callerResult.Value!.WorkspaceId, cancellationToken);
        return settings is null
            ? Result<JoinCodeDto>.Failure(Error.NotFound("Gym.SettingsNotFound", "This gym has no settings yet."))
            : Result<JoinCodeDto>.Success(new JoinCodeDto(settings.JoinCode, settings.JoinCodeActive));
    }
}
