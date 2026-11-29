using Core.Application.Common.Cqrs;
using Core.Application.Features.Settings.Queries.GetAppSettings;

namespace Core.Application.Features.Settings.Commands.UpdateAppSettings;

public sealed record UpdateAppSettingsCommand(
    bool RequireEmailVerification,
    bool MfaFeatureEnabled,
    bool? ForceEmailVerificationAtSignIn = null) : ICommand<AppSettingsResponse>;
