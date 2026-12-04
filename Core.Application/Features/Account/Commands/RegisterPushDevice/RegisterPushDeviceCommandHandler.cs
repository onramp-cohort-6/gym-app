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

    /// <summary>
    /// A token another account holds changes hands only when that registration has been silent this long (its device
    /// refreshes <c>LastSeenAt</c> whenever it registers). A live registration is never taken over: a push token is the
    /// only secret that addresses a device, and the device can receive MFA codes, so "last writer wins" would let anyone
    /// who learned a token redirect its pushes. Whoever holds the live registration frees the token by removing the device.
    /// </summary>
    public static readonly TimeSpan MoveAfterIdle = TimeSpan.FromDays(30);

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
                // Only a registration that has gone quiet can change hands (see MoveAfterIdle); a live one is refused
                // without saying whose it is.
                if (now - device.LastSeenAt < MoveAfterIdle)
                {
                    logger.LogWarning(
                        "Push device registration refused — token {TokenHint} is held by another account that is still active, UserId={UserId}",
                        PushRecipient.Hint(token), caller.UserId);
                    return Result<PushDeviceResponse>.Failure(Error.Conflict(
                        "PushDevice.TokenInUse",
                        "This device is already registered to another account. Remove it there first."));
                }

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
