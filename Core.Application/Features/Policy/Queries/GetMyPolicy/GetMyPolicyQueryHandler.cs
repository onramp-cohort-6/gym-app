using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Policy;
using Core.Application.Features.FeatureSwitches;

namespace Core.Application.Features.Policy.Queries.GetMyPolicy;

public sealed class GetMyPolicyQueryHandler(
    IOrganisationPolicy policy,
    ICallerContextService callerContextService,
    IFeatureGate featureGate) : IRequestHandler<GetMyPolicyQuery, Result<MyPolicyResponse>>
{
    public async Task<Result<MyPolicyResponse>> Handle(GetMyPolicyQuery request, CancellationToken cancellationToken)
    {
        var snapshot = await policy.GetSnapshotAsync(cancellationToken);

        var capabilities = Enum.GetValues<Capability>().ToDictionary(
            c => char.ToLowerInvariant(c.ToString()[0]) + c.ToString()[1..],
            snapshot.IsEnabled);

        // UI hint only (the gate is EmailVerificationEnforcementBehavior): lets the client route
        // to the verification screen before any call is refused.
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        var mustVerifyEmail = callerResult.IsSuccess && EmailVerificationRule.IsRequired(snapshot, callerResult.Value!);

        IReadOnlyList<string> features = callerResult.IsSuccess
            ? await featureGate.GetEnabledKeysAsync(callerResult.Value!.UserId, callerResult.Value.WorkspaceId, cancellationToken)
            : [];

        // A platform admin can never lose the keys that keep the platform reachable (no lock-out).
        if (callerResult.IsSuccess && callerResult.Value!.IsPlatformAdmin)
        {
            features = features.Union(FeatureSwitchRules.Protected).ToList();
        }

        return Result<MyPolicyResponse>.Success(new MyPolicyResponse(
            capabilities,
            snapshot.MfaChannels.Select(c => c.ToString()).ToList(),
            snapshot.MfaRetiringChannel is { } rc && snapshot.MfaRetireDeadline is { } rd
                ? new MfaChannelRetiringDto(rc.ToString(), rd)
                : null,
            mustVerifyEmail,
            features,
            callerResult.IsSuccess && callerResult.Value!.IsPlatformAdmin && !snapshot.SetupCompleted));
    }
}
