using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Booking.Contracts;
using Core.Domain.Bookings;

namespace Core.Application.Features.Booking.Commands.CreateSpace;

public sealed class CreateSpaceCommandHandler(
    ICallerContextService callerContextService,
    ISpaceRepository spaces,
    IActivityLogService activityLogService) : IRequestHandler<CreateSpaceCommand, Result<SpaceDto>>
{
    public async Task<Result<SpaceDto>> Handle(CreateSpaceCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<SpaceDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (SpaceFields.CheckHours(request.Space.Hours) is { } invalid)
            return Result<SpaceDto>.Failure(invalid);

        var space = new Space { Id = Guid.NewGuid(), WorkspaceId = caller.WorkspaceId };
        SpaceFields.Apply(space, request.Space);
        if (await spaces.NameTakenAsync(space.Name, null, cancellationToken))
            return Result<SpaceDto>.Failure(SpaceFields.NameTaken);

        var hours = SpaceFields.NewHours(space, request.Space.Hours);
        spaces.Add(space);
        if (!await spaces.SaveWithHoursAsync(space, hours, cancellationToken))
            return Result<SpaceDto>.Failure(SpaceFields.NameTaken);

        await activityLogService.LogAsync(caller.UserId, caller.WorkspaceId, "Space", space.Id, "Created", cancellationToken: cancellationToken);
        return Result<SpaceDto>.Success(SpaceFields.ToDto(space, hours));
    }
}
