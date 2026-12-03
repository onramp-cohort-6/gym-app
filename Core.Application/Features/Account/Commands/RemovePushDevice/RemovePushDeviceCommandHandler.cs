using System.Text.Json;
using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Account.Commands.RemovePushDevice;

public sealed class RemovePushDeviceCommandHandler(
    ICallerContextService callerContextService,
    IPushDeviceRepository pushDeviceRepository,
    IActivityLogService activityLogService) : IRequestHandler<RemovePushDeviceCommand, Result>
{
    public async Task<Result> Handle(RemovePushDeviceCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var device = await pushDeviceRepository.GetOwnedAsync(caller.UserId, request.DeviceId, cancellationToken);
        if (device is null)
            return Result.Failure(Error.NotFound("PushDevice.NotFound", "Device not found."));

        var platform = device.Platform;
        pushDeviceRepository.Remove(device);
        await pushDeviceRepository.SaveChangesAsync(cancellationToken);

        await activityLogService.LogAsync(
            caller.UserId, caller.WorkspaceId, "PushDevice", request.DeviceId, "Removed",
            JsonSerializer.Serialize(new { platform }), cancellationToken);

        return Result.Success();
    }
}
