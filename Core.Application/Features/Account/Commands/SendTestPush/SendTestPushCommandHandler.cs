using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Account.Commands.SendTestPush;

public sealed class SendTestPushCommandHandler(
    ICallerContextService callerContextService,
    IPushDeviceRepository pushDeviceRepository,
    IPushDeliveryService pushDeliveryService) : IRequestHandler<SendTestPushCommand, Result<SendTestPushResponse>>
{
    private const string DefaultTitle = "Test notification";
    private const string DefaultBody = "This is a test push from your account settings.";

    public async Task<Result<SendTestPushResponse>> Handle(SendTestPushCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<SendTestPushResponse>.Failure(callerResult.Error);
        var userId = callerResult.Value!.UserId;

        if (request.DeviceId is { } deviceId
            && await pushDeviceRepository.GetOwnedAsync(userId, deviceId, cancellationToken) is null)
            return Result<SendTestPushResponse>.Failure(Error.NotFound("PushDevice.NotFound", "Device not found."));

        var result = await pushDeliveryService.SendToUserAsync(
            userId,
            string.IsNullOrWhiteSpace(request.Title) ? DefaultTitle : request.Title.Trim(),
            string.IsNullOrWhiteSpace(request.Body) ? DefaultBody : request.Body.Trim(),
            request.DeviceId,
            cancellationToken);

        if (result.Attempted == 0)
            return Result<SendTestPushResponse>.Failure(Error.NotFound("PushDevice.NoDevices", "You have no registered devices."));

        return Result<SendTestPushResponse>.Success(new SendTestPushResponse(result.Attempted, result.Delivered, result.Pruned, result.Failed));
    }
}
