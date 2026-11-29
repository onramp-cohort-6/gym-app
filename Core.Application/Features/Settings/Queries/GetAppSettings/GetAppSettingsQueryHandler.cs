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
    IFeatureGate featureGate) : IRequestHandler<GetAppSettingsQuery, Result<AppSettingsResponse>>
{
    public async Task<Result<AppSettingsResponse>> Handle(GetAppSettingsQuery request, CancellationToken cancellationToken)
    {
        var settings = await appSettingsRepository.GetAsync(cancellationToken);
        var snapshot = await policy.GetSnapshotAsync(cancellationToken);

        return Result<AppSettingsResponse>.Success(new AppSettingsResponse(
            settings.RequireEmailVerification,
            settings.MfaFeatureEnabled,
            await featureGate.IsPlatformEnabledAsync(FeatureRegistry.Keys.SignUp, cancellationToken),
            snapshot.IsEnabled(Capability.PasswordResetEmail),
            settings.ForceEmailVerificationAtSignIn));
    }
}
