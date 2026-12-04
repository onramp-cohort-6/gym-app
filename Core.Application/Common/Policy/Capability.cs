namespace Core.Application.Common.Policy;

/// <summary>
/// Everything feature code may ask the policy about. Names are a frozen contract: the
/// frontend reads them (camelCased) from <c>GET /api/v1/me/policy</c>.
/// </summary>
public enum Capability
{
    EmailVerification,
    MfaTotp,
    MfaEmail,
    MfaSms,
    MfaWhatsApp,
    MfaPush,
    NotificationEmail,
    NotificationSms,
    NotificationWhatsApp,
    NotificationPush,
    SecurityAlertEmails,
    Invites,
    SendTestEmail,
    PasswordResetEmail,
    GoogleSignIn,
    PhoneVerification,
    MfaResetEmail
}
