using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Booking.Contracts;
using Core.Domain.Identity;

namespace Core.Application.Features.Booking.Queries.GetService;

public sealed class GetServiceQueryHandler(
    ICallerContextService callerContextService,
    IGymServiceRepository serviceRepository) : IRequestHandler<GetServiceQuery, Result<ServiceDto>>
{
    public async Task<Result<ServiceDto>> Handle(GetServiceQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<ServiceDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var service = await serviceRepository.GetAsync(request.Id, cancellationToken);
        if (service is null || (!service.IsActive && !caller.PermissionNames.Contains(PermissionCatalog.Names.ServicesManage)))
            return Result<ServiceDto>.Failure(ServiceErrors.NotFound);

        var upcoming = await serviceRepository.ListUpcomingSessionsAsync([service.Id], DateTimeOffset.UtcNow, cancellationToken);
        return Result<ServiceDto>.Success(ServiceMapping.ToDto(service, upcoming));
    }
}
