using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Booking.Contracts;
using Core.Domain.Bookings;

namespace Core.Application.Features.Booking.Commands.CreateService;

public sealed class CreateServiceCommandHandler(
    ICallerContextService callerContextService,
    IGymServiceRepository serviceRepository,
    IActivityLogService activityLogService) : IRequestHandler<CreateServiceCommand, Result<ServiceDto>>
{
    public async Task<Result<ServiceDto>> Handle(CreateServiceCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<ServiceDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var service = new Service { Id = Guid.NewGuid(), WorkspaceId = caller.WorkspaceId };
        ServiceFields.Apply(service, request.Service);

        serviceRepository.Add(service);
        await serviceRepository.SaveChangesAsync(cancellationToken);

        await activityLogService.LogAsync(caller.UserId, caller.WorkspaceId, "Service", service.Id, "Created",
            cancellationToken: cancellationToken);

        return Result<ServiceDto>.Success(ServiceMapping.ToDto(service, [], null));
    }
}
