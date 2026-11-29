namespace Core.Domain.Identity;

/// <summary>
/// Per-user notification preferences, in their own table (previously a single
/// <c>User.NotificationPreferences</c> jsonb blob). <see cref="UserId"/> is both this table's
/// primary key and its FK to <c>Users.Id</c> — same shared-key one-to-one pattern as
/// <see cref="MfaSettings"/>.
/// </summary>
public sealed class NotificationSettings
{
    /// <summary>Primary key and FK to <see cref="User.Id"/> — shared-key one-to-one.</summary>
    public Guid UserId { get; set; }

    /// <summary>Show desktop/browser push popups for new notifications.</summary>
    public bool Desktop { get; set; } = true;

    /// <summary>Show the unread-count badge on the notification bell icon.</summary>
    public bool UnreadMessageBadge { get; set; } = true;

    /// <summary>
    /// JSON array of email categories the user wants emailed about, e.g.
    /// <c>["newsAndUpdate","productUpdates"]</c>. Stored as raw JSON text (jsonb column) and
    /// (de)serialized by the handlers — same approach the old <c>NotificationPreferences</c>
    /// blob used, just narrowed to only this one still-variable-length field now that the
    /// scalar fields have their own real columns.
    /// </summary>
    public string Email { get; set; } = "[\"newsAndUpdate\"]";

    /// <summary>In-app "notify me about" scope, e.g. "allActivity" or "mentions".</summary>
    public string NotifyMeAbout { get; set; } = "allActivity";
}
