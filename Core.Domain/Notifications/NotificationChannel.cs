namespace Core.Domain.Notifications;

[Flags]
public enum NotificationChannel
{
    None     = 0,
    Internal = 1,   // implemented in Phase 1
    Email    = 2,   // stored, no-op until Phase 2
    SMS      = 4,   // stored, no-op until Phase 2
    WhatsApp = 8    // stored, no-op until Phase 2
}
