using MediatR;
using Core.Application.Common;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Booking.Contracts;

namespace Core.Application.Features.Booking.Commands.UpdateService;

public sealed class UpdateServiceCommandHandler(
    ICallerContextService callerContextService,
    IGymServiceRepository serviceRepository,
    IGymTimeZoneProvider timeZoneProvider,
    IActivityLogService activityLogService) : IRequestHandler<UpdateServiceCommand, Result<ServiceDto>>
{
    public async Task<Result<ServiceDto>> Handle(UpdateServiceCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<ServiceDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var service = await serviceRepository.GetAsync(request.Id, cancellationToken);
        if (service is null)
            return Result<ServiceDto>.Failure(ServiceErrors.NotFound);

        ServiceFields.Apply(service, request.Service);
        await serviceRepository.SaveChangesAsync(cancellationToken);

        await activityLogService.LogAsync(caller.UserId, caller.WorkspaceId, "Service", service.Id, "Updated",
            cancellationToken: cancellationToken);

        var upcoming = await serviceRepository.ListUpcomingSessionsAsync([service.Id], DateTimeOffset.UtcNow, cancellationToken);
        var zone = await timeZoneProvider.GetAsync(caller.WorkspaceId, cancellationToken);
        return Result<ServiceDto>.Success(ServiceMapping.ToDto(service, upcoming, zone.IsSuccess ? zone.Value : null));
    }
}
