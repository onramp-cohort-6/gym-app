using System.Text.Json;
using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Notifications;
using Core.Application.Features.Account.Queries.GetMyPushDevices;
using Core.Domain.Identity;

namespace Core.Application.Features.Account.Commands.RegisterPushDevice;

public sealed class RegisterPushDeviceCommandHandler(
    ICallerContextService callerContextService,
    IPushDeviceRepository pushDeviceRepository,
    IActivityLogService activityLogService,
    ILogger<RegisterPushDeviceCommandHandler> logger) : IRequestHandler<RegisterPushDeviceCommand, Result<PushDeviceResponse>>
{
    public const int MaxTokenLength = 512;

    /// <summary>Most devices one account can hold; the user removes one to add another.</summary>
    public const int MaxDevicesPerUser = 10;

    public async Task<Result<PushDeviceResponse>> Handle(RegisterPushDeviceCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<PushDeviceResponse>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var token = request.Token.Trim();
        var platform = PushPlatforms.Normalize(request.Platform);
        var name = string.IsNullOrWhiteSpace(request.Name) ? null : request.Name.Trim();
        var now = DateTimeOffset.UtcNow;

        var device = await pushDeviceRepository.GetByTokenAsync(token, cancellationToken);
        var action = "Registered";

        if (device is null)
        {
            if (await pushDeviceRepository.CountByUserAsync(caller.UserId, cancellationToken) >= MaxDevicesPerUser)
                return Result<PushDeviceResponse>.Failure(Error.Conflict(
                    "PushDevice.LimitReached", $"You can register at most {MaxDevicesPerUser} devices. Remove one first."));

            device = new PushDevice
            {
                Id = Guid.NewGuid(),
                UserId = caller.UserId,
                Token = token,
                Platform = platform,
                Name = name,
                LastSeenAt = now
            };
            pushDeviceRepository.Add(device);
        }
        else
        {
            if (device.UserId != caller.UserId)
            {
                // The device now belongs to whoever is signed in on it; the previous owner stops receiving pushes here.
                // The per-user cap applies to the new owner too.
                if (await pushDeviceRepository.CountByUserAsync(caller.UserId, cancellationToken) >= MaxDevicesPerUser)
                    return Result<PushDeviceResponse>.Failure(Error.Conflict(
                        "PushDevice.LimitReached", $"You can register at most {MaxDevicesPerUser} devices. Remove one first."));
                device.UserId = caller.UserId;
                action = "Moved";
            }
            else
            {
                action = "Refreshed";
            }

            device.Platform = platform;
            device.Name = name ?? device.Name;
            device.LastSeenAt = now;
        }

        var saved = await pushDeviceRepository.SaveChangesAsRegistrationResultAsync(cancellationToken);
        if (!saved.IsSuccess)
            return Result<PushDeviceResponse>.Failure(saved.Error);

        if (action != "Refreshed")
        {
            await activityLogService.LogAsync(
                caller.UserId, caller.WorkspaceId, "PushDevice", device.Id, action,
                JsonSerializer.Serialize(new { platform }), cancellationToken);
        }

        logger.LogInformation("Push device {Action} — UserId={UserId} DeviceId={DeviceId} Platform={Platform} Token={TokenHint}",
            action, caller.UserId, device.Id, platform, PushRecipient.Hint(token));

        return Result<PushDeviceResponse>.Success(new PushDeviceResponse(
            device.Id, device.Platform, device.Name, PushRecipient.Hint(device.Token), device.LastSeenAt, device.CreatedAt));
    }
}
