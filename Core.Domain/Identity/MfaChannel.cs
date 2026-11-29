namespace Core.Domain.Identity;

/// <summary>
/// One channel concept shared by a user's enabled-MFA flags and by
/// <c>INotificationStrategy.Channel</c> — not to be confused with the unrelated
/// <see cref="Core.Domain.Notifications.NotificationChannel"/> [Flags] enum used by the admin-composed
/// Notifications feature, which serves a different purpose (broadcast messaging, not MFA).
/// </summary>
public enum MfaChannel
{
    Totp = 0,
    Email = 1,
    Sms = 2,
    WhatsApp = 3,
    PushNotification = 4
}
