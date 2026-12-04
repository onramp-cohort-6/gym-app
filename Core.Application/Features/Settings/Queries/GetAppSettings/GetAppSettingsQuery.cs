using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Settings.Queries.GetAppSettings;

/// <summary>
/// Public, unauthenticated on purpose — a frontend needs to know whether email verification /
/// MFA are required before it can decide what the login/register UI should even show.
/// </summary>
public sealed record GetAppSettingsQuery : IQuery<AppSettingsResponse>;

public sealed record AppSettingsResponse(
    bool RequireEmailVerification,
    bool MfaFeatureEnabled,
    bool SignUpOpen,
    bool PasswordResetByEmail = false,
    bool ForceEmailVerificationAtSignIn = false,
    bool GoogleSignIn = false,
    string? GoogleClientId = null,
    bool MfaResetByEmail = false,
    bool PhoneLogin = true);
