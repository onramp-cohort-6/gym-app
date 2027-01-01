using MediatR;
using Core.Application.Common;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.CheckIn.Contracts;
using Core.Domain.Gyms;

namespace Core.Application.Features.CheckIn.Queries.GetCheckInStatus;

public sealed class GetCheckInStatusQueryHandler(
    ICallerContextService callerContextService,
    IGymRepository gymRepository,
    ICheckInRepository checkInRepository,
    IGymTimeZoneProvider gymTimeZoneProvider) : IRequestHandler<GetCheckInStatusQuery, Result<CheckInStatusDto>>
{
    public async Task<Result<CheckInStatusDto>> Handle(GetCheckInStatusQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<CheckInStatusDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var zoneResult = await gymTimeZoneProvider.GetAsync(caller.WorkspaceId, cancellationToken);
        if (!zoneResult.IsSuccess)
            return Result<CheckInStatusDto>.Failure(zoneResult.Error);

        var today = GymTime.Today(DateTimeOffset.UtcNow, zoneResult.Value!);
        var checkedInAt = await checkInRepository.GetAcceptedAtAsync(caller.UserId, today, cancellationToken);

        // A gym with no settings row yet reads the defaults and has no position.
        var settings = await gymRepository.GetSettingsAsync(caller.WorkspaceId, cancellationToken) ?? new GymSettings();

        return Result<CheckInStatusDto>.Success(new CheckInStatusDto(
            checkedInAt is not null, checkedInAt, settings.Latitude, settings.Longitude, settings.CheckInRadiusMeters));
    }
}
