using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Policy;
using Core.Application.Features.Settings.Queries.GetAppSettings;

namespace Core.Application.Features.Settings.Commands.UpdateAppSettings;

/// <summary>
/// SuperAdmin-only, checked in the handler (not a granular <c>PermissionCatalog</c> entry) —
/// mirrors <c>ChangeEmailCommandHandler</c>'s precedent for actions that should never be
/// delegatable to a regular Admin, since this toggles security behavior for every workspace.
/// </summary>
public sealed class UpdateAppSettingsCommandHandler(
    ICallerContextService callerContextService,
    IAppSettingsRepository appSettingsRepository,
    IOrganisationPolicy policy,
    IFeatureGate featureGate,
    IGoogleTokenValidator googleTokenValidator,
    IActivityLogService activityLogService,
    ILogger<UpdateAppSettingsCommandHandler> logger) : IRequestHandler<UpdateAppSettingsCommand, Result<AppSettingsResponse>>
{
    public async Task<Result<AppSettingsResponse>> Handle(UpdateAppSettingsCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<AppSettingsResponse>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (!caller.IsPlatformAdmin)
        {
            logger.LogWarning("UpdateAppSettings denied for UserId={UserId} — caller is not SuperAdmin", caller.UserId);
            return Result<AppSettingsResponse>.Failure(Error.Forbidden("Auth.Forbidden", "Only SuperAdmin can change app settings."));
        }

        var settings = await appSettingsRepository.GetAsync(cancellationToken);
        settings.RequireEmailVerification = request.RequireEmailVerification;
        settings.MfaFeatureEnabled = request.MfaFeatureEnabled;
        if (request.ForceEmailVerificationAtSignIn is { } force)
            settings.ForceEmailVerificationAtSignIn = force;   // null = leave unchanged
        await appSettingsRepository.SaveChangesAsync(cancellationToken);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: caller.WorkspaceId,
            entityType: "AppSettings",
            entityId: settings.Id,
            action: "Updated",
            metadata: System.Text.Json.JsonSerializer.Serialize(new
            {
                requireEmailVerification = settings.RequireEmailVerification,
                mfaFeatureEnabled = settings.MfaFeatureEnabled,
                forceEmailVerificationAtSignIn = settings.ForceEmailVerificationAtSignIn
            }),
            cancellationToken: cancellationToken);

        logger.LogInformation(
            "App settings updated — UserId={UserId} RequireEmailVerification={RequireEmailVerification} MfaFeatureEnabled={MfaFeatureEnabled}",
            caller.UserId, settings.RequireEmailVerification, settings.MfaFeatureEnabled);

        var snapshot = await policy.GetSnapshotAsync(cancellationToken);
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
