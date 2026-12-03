using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Notifications;

namespace Core.Application.Features.Account.Queries.GetMyPushDevices;

public sealed class GetMyPushDevicesQueryHandler(
    ICallerContextService callerContextService,
    IPushDeviceRepository pushDeviceRepository) : IRequestHandler<GetMyPushDevicesQuery, Result<IReadOnlyList<PushDeviceResponse>>>
{
    public async Task<Result<IReadOnlyList<PushDeviceResponse>>> Handle(GetMyPushDevicesQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<IReadOnlyList<PushDeviceResponse>>.Failure(callerResult.Error);

        var devices = await pushDeviceRepository.ListByUserAsync(callerResult.Value!.UserId, cancellationToken);

        IReadOnlyList<PushDeviceResponse> response = devices
            .Select(d => new PushDeviceResponse(d.Id, d.Platform, d.Name, PushRecipient.Hint(d.Token), d.LastSeenAt, d.CreatedAt))
            .ToList();

        return Result<IReadOnlyList<PushDeviceResponse>>.Success(response);
    }
}
