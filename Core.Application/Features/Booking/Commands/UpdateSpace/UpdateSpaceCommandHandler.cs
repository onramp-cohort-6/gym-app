using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Booking.Contracts;

namespace Core.Application.Features.Booking.Commands.UpdateSpace;

public sealed class UpdateSpaceCommandHandler(
    ICallerContextService callerContextService,
    ISpaceRepository spaces,
    IActivityLogService activityLogService) : IRequestHandler<UpdateSpaceCommand, Result<SpaceDto>>
{
    public async Task<Result<SpaceDto>> Handle(UpdateSpaceCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<SpaceDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var space = await spaces.GetAsync(request.Id, cancellationToken);
        if (space is null)
            return Result<SpaceDto>.Failure(SessionRules.SpaceNotFound);
        if (SpaceFields.CheckHours(request.Space.Hours) is { } invalid)
            return Result<SpaceDto>.Failure(invalid);

        SpaceFields.Apply(space, request.Space);
        if (await spaces.NameTakenAsync(space.Name, space.Id, cancellationToken))
            return Result<SpaceDto>.Failure(SpaceFields.NameTaken);

        var hours = SpaceFields.NewHours(space, request.Space.Hours);
        if (!await spaces.SaveWithHoursAsync(space, hours, cancellationToken))
            return Result<SpaceDto>.Failure(SpaceFields.NameTaken);

        await activityLogService.LogAsync(caller.UserId, caller.WorkspaceId, "Space", space.Id, "Updated", cancellationToken: cancellationToken);
        return Result<SpaceDto>.Success(SpaceFields.ToDto(space, hours));
    }
}
