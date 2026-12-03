using Core.Domain.Identity;

namespace Core.Application.Common.Policy;

/// <summary>Static facts about capabilities: which service each one needs.</summary>
public static class CapabilityMap
{
    /// <summary>The service a capability depends on; <c>null</c> when it needs none (Totp).</summary>
    public static ServiceKind? ServiceFor(Capability capability) => capability switch
    {
        Capability.EmailVerification or Capability.MfaEmail or Capability.NotificationEmail
            or Capability.SecurityAlertEmails or Capability.Invites or Capability.SendTestEmail
            or Capability.PasswordResetEmail => ServiceKind.Email,
        Capability.MfaSms or Capability.NotificationSms => ServiceKind.Sms,
        Capability.MfaWhatsApp or Capability.NotificationWhatsApp => ServiceKind.WhatsApp,
        Capability.MfaPush or Capability.NotificationPush => ServiceKind.Push,
        Capability.GoogleSignIn => ServiceKind.GoogleSignIn,
        _ => null
    };

    /// <summary>The capability an MFA channel needs; <c>null</c> for Totp (governed by <c>MfaFeatureEnabled</c> only).</summary>
    public static Capability? ForMfaChannel(MfaChannel channel) => channel switch
    {
        MfaChannel.Email => Capability.MfaEmail,
        MfaChannel.Sms => Capability.MfaSms,
        MfaChannel.WhatsApp => Capability.MfaWhatsApp,
        MfaChannel.PushNotification => Capability.MfaPush,
        _ => null
    };
}
