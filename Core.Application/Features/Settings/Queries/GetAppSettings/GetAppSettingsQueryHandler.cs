using MediatR;
using Core.Application.Common;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Policy;

namespace Core.Application.Features.Settings.Queries.GetAppSettings;

public sealed class GetAppSettingsQueryHandler(
    IAppSettingsRepository appSettingsRepository,
    IOrganisationPolicy policy,
    IFeatureGate featureGate,
    IGoogleTokenValidator googleTokenValidator) : IRequestHandler<GetAppSettingsQuery, Result<AppSettingsResponse>>
{
    public async Task<Result<AppSettingsResponse>> Handle(GetAppSettingsQuery request, CancellationToken cancellationToken)
    {
        var settings = await appSettingsRepository.GetAsync(cancellationToken);
        var snapshot = await policy.GetSnapshotAsync(cancellationToken);

        // Google sign-in is offered only when a client id is configured AND the platform's socialLogin switch is on.
        var googleOn = snapshot.IsEnabled(Capability.GoogleSignIn)
            && await featureGate.IsPlatformEnabledAsync(FeatureRegistry.Keys.SocialLogin, cancellationToken);

        return Result<AppSettingsResponse>.Success(new AppSettingsResponse(
            settings.RequireEmailVerification,
            settings.MfaFeatureEnabled,
            await featureGate.IsPlatformEnabledAsync(FeatureRegistry.Keys.SignUp, cancellationToken),
            snapshot.IsEnabled(Capability.PasswordResetEmail),
            settings.ForceEmailVerificationAtSignIn,
            GoogleSignIn: googleOn,
            GoogleClientId: googleOn ? googleTokenValidator.ClientId : null,
            MfaResetByEmail: snapshot.IsEnabled(Capability.MfaResetEmail),
            PhoneLogin: await featureGate.IsPlatformEnabledAsync(FeatureRegistry.Keys.PhoneLogin, cancellationToken)));
    }
}
