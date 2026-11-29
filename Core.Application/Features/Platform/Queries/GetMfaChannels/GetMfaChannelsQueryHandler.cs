using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Policy;
using Core.Domain.Identity;

namespace Core.Application.Features.Platform.Queries.GetMfaChannels;

public sealed class GetMfaChannelsQueryHandler(
    ICallerContextService callerContextService,
    IOrganisationPolicy policy,
    IServiceRegistry serviceRegistry) : IRequestHandler<GetMfaChannelsQuery, Result<IReadOnlyList<MfaChannelStateDto>>>
{
    public async Task<Result<IReadOnlyList<MfaChannelStateDto>>> Handle(GetMfaChannelsQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<IReadOnlyList<MfaChannelStateDto>>.Failure(callerResult.Error);
        if (!callerResult.Value!.IsPlatformAdmin)
            return Result<IReadOnlyList<MfaChannelStateDto>>.Failure(Error.Forbidden(
                "Auth.Forbidden", "Only a platform admin can manage MFA channels."));

        var snapshot = await policy.GetSnapshotAsync(cancellationToken);
        var list = new List<MfaChannelStateDto>();
        foreach (var channel in Enum.GetValues<MfaChannel>())
        {
            var serviceActive = await MfaChannelServices.IsServiceActiveAsync(channel, serviceRegistry, cancellationToken);
            var enabled = snapshot.MfaChannelSwitches.TryGetValue(channel, out var on) && on;
            var usable = snapshot.MfaChannels.Contains(channel);
            string? reason = !snapshot.MfaFeatureEnabled ? "Mfa.FeatureOff" : !serviceActive ? "Mfa.ServiceInactive" : null;
            var retiring = snapshot.MfaRetiringChannel == channel ? snapshot.MfaRetireDeadline : null;
            list.Add(new MfaChannelStateDto(
                channel.ToString(), enabled, serviceActive, usable,
                CanEnable: reason is null && !enabled, reason, retiring));
        }

        return Result<IReadOnlyList<MfaChannelStateDto>>.Success(list);
    }
}

internal static class MfaChannelServices
{
    /// <summary>Totp has no delivery service and is always "active"; the others need their service.</summary>
    public static async Task<bool> IsServiceActiveAsync(MfaChannel channel, IServiceRegistry registry, CancellationToken ct)
    {
        var capability = CapabilityMap.ForMfaChannel(channel);
        if (capability is null)
            return true;
        var service = CapabilityMap.ServiceFor(capability.Value);
        return service is null || await registry.IsActiveAsync(service.Value, ct);
    }
}
