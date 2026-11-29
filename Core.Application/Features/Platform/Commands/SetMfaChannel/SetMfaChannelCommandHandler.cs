using System.Text.Json;
using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Policy;
using Core.Application.Features.Platform.Queries.GetMfaChannels;
using Core.Domain.Identity;

namespace Core.Application.Features.Platform.Commands.SetMfaChannel;

public sealed class SetMfaChannelCommandHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    IOrganisationPolicy policy,
    IServiceRegistry serviceRegistry,
    IMfaChannelSettingsWriter writer,
    IActivityLogService activityLogService,
    ILogger<SetMfaChannelCommandHandler> logger) : IRequestHandler<SetMfaChannelCommand, Result<SetMfaChannelResponse>>
{
    public async Task<Result<SetMfaChannelResponse>> Handle(SetMfaChannelCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<SetMfaChannelResponse>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (!caller.IsPlatformAdmin)
            return Result<SetMfaChannelResponse>.Failure(Error.Forbidden(
                "Auth.Forbidden", "Only a platform admin can manage MFA channels."));

        var user = await userRepository.GetByIdAsync(caller.UserId, cancellationToken);
        if (user is null)
            return Result<SetMfaChannelResponse>.Failure(Error.NotFound("User.NotFound", "User not found."));
        if (!passwordHasher.VerifyPassword(request.Password, user.PasswordHash))
            return Result<SetMfaChannelResponse>.Failure(Error.Unauthorized(
                "Auth.InvalidCredentials", "Current password is required."));

        var snapshot = await policy.GetSnapshotAsync(cancellationToken);
        var channel = request.Channel;
        var currentlyOn = snapshot.MfaChannelSwitches.TryGetValue(channel, out var on) && on;

        if (request.Enabled)
        {
            if (!await MfaChannelServices.IsServiceActiveAsync(channel, serviceRegistry, cancellationToken))
                return Result<SetMfaChannelResponse>.Failure(Error.Conflict(
                    "Mfa.ServiceInactive", "This channel's delivery service is not active."));

            await writer.SetSwitchAsync(channel, true, cancellationToken);
            await LogAsync(caller, "MfaChannelEnabled", new { channel = channel.ToString() }, cancellationToken);
            return Result<SetMfaChannelResponse>.Success(new SetMfaChannelResponse(channel.ToString(), "Enabled", null));
        }

        if (!currentlyOn)
            return Result<SetMfaChannelResponse>.Success(new SetMfaChannelResponse(channel.ToString(), "Disabled", null));

        var others = snapshot.MfaChannels.Where(c => c != channel).ToList();
        var impact = await userRepository.GetMfaChannelImpactAsync(channel, others, cancellationToken);
        var strands = snapshot.MfaFeatureEnabled && impact.Stranded > 0;

        if (strands && !request.RetireFirst)
        {
            logger.LogWarning(
                "SetMfaChannel refused — Channel={Channel} would strand {Stranded} users", channel, impact.Stranded);
            return Result<SetMfaChannelResponse>.Failure(Error.Conflict(
                "Mfa.LastChannel",
                $"{impact.Stranded} user(s) would be left with no usable MFA method and no recovery code. Use retire-before-off, or let them add another method first."));
        }

        if (request.RetireFirst)
        {
            if (snapshot.MfaRetiringChannel is { } other && other != channel)
                return Result<SetMfaChannelResponse>.Failure(Error.Conflict(
                    "Mfa.RetireInProgress", $"Channel {other} is already being retired."));

            var deadline = DateTimeOffset.UtcNow.AddDays(request.RetireDays);
            await writer.StartRetireAsync(channel, deadline, cancellationToken);
            await LogAsync(caller, "MfaChannelRetireStarted",
                new { channel = channel.ToString(), deadline, affected = impact.Affected, stranded = impact.Stranded },
                cancellationToken);
            return Result<SetMfaChannelResponse>.Success(new SetMfaChannelResponse(channel.ToString(), "Retiring", deadline));
        }

        await writer.SetSwitchAsync(channel, false, cancellationToken);
        await LogAsync(caller, "MfaChannelDisabledPlatformWide",
            new { channel = channel.ToString(), affected = impact.Affected }, cancellationToken);
        return Result<SetMfaChannelResponse>.Success(new SetMfaChannelResponse(channel.ToString(), "Disabled", null));
    }

    private Task LogAsync(CallerContext caller, string action, object metadata, CancellationToken ct) =>
        activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: caller.WorkspaceId,
            entityType: "AppSettings",
            entityId: AppSettings.SingletonId,
            action: action,
            metadata: JsonSerializer.Serialize(metadata),
            cancellationToken: ct);
}
