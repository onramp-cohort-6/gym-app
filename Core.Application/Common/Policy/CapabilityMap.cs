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
            or Capability.PasswordResetEmail or Capability.MfaResetEmail => ServiceKind.Email,
        Capability.MfaSms or Capability.NotificationSms or Capability.PhoneVerification => ServiceKind.Sms,
        Capability.MfaWhatsApp or Capability.NotificationWhatsApp => ServiceKind.WhatsApp,
        Capability.MfaPush or Capability.NotificationPush => ServiceKind.Push,
        Capability.GoogleSignIn => ServiceKind.GoogleSignIn,
        _ => null
    };

    /// <summary>The capability of sending an ordinary notification over a channel (not an MFA code); <c>null</c> when none applies.
    /// Unlike <see cref="ForMfaChannel"/> it ignores the per-channel MFA switches: switching WhatsApp off for MFA must not stop notifications.</summary>
    public static Capability? ForNotificationChannel(MfaChannel channel) => channel switch
    {
        MfaChannel.Email => Capability.NotificationEmail,
        MfaChannel.Sms => Capability.NotificationSms,
        MfaChannel.WhatsApp => Capability.NotificationWhatsApp,
        MfaChannel.PushNotification => Capability.NotificationPush,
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
