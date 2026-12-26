using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.CheckIn.Contracts;

namespace Core.Application.Features.CheckIn.Queries.GetCheckInQr;

public sealed class GetCheckInQrQueryHandler(
    ICallerContextService callerContextService,
    IGymRepository gymRepository,
    IWorkspaceRepository workspaceRepository) : IRequestHandler<GetCheckInQrQuery, Result<CheckInQrDto>>
{
    public async Task<Result<CheckInQrDto>> Handle(GetCheckInQrQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<CheckInQrDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var settings = await gymRepository.GetSettingsAsync(caller.WorkspaceId, cancellationToken);
        if (settings is null)
            return Result<CheckInQrDto>.Failure(Error.NotFound("Gym.SettingsNotFound", "This gym has no settings yet."));

        var workspace = await workspaceRepository.GetByIdAsync(caller.WorkspaceId, cancellationToken);
        if (workspace is null)
            return Result<CheckInQrDto>.Failure(Error.NotFound("Workspace.NotFound", "Gym not found."));

        return Result<CheckInQrDto>.Success(new CheckInQrDto(settings.CheckInQrToken, workspace.DisplayName ?? workspace.Name));
    }
}
