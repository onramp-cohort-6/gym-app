namespace Core.Application.Common.Webhooks;

/// <summary>One event type a webhook endpoint can subscribe to.</summary>
public sealed record WebhookEventType(string Key, string Title, string Description);

/// <summary>
/// The documented catalog of outbound webhook events (Plan.md Phase 14) and the one mapping from the
/// activity-log entries that already exist ("entity type + action") to an event type. Adding an event is one
/// line here plus a docs row; nothing else changes.
/// </summary>
public static class WebhookEventCatalog
{
    public static class Types
    {
        public const string UserCreated = "user.created";
        public const string UserUpdated = "user.updated";
        public const string UserDeleted = "user.deleted";
        public const string UserRestored = "user.restored";
        public const string InviteAccepted = "invite.accepted";
        public const string MemberRemoved = "member.removed";
        public const string MemberLeft = "member.left";
        public const string MemberRoleChanged = "member.role_changed";
        public const string WorkspaceRenamed = "workspace.renamed";
        public const string WorkspaceSuspended = "workspace.suspended";
        public const string WorkspaceReactivated = "workspace.reactivated";

        /// <summary>Sent by the "send test event" action only. Never subscribable; every endpoint can receive it.</summary>
        public const string Test = "webhook.test";
    }

    public static readonly IReadOnlyList<WebhookEventType> All =
    [
        new(Types.UserCreated, "User created", "An account was created in the workspace."),
        new(Types.UserUpdated, "User updated", "A user's account or profile was changed by an admin."),
        new(Types.UserDeleted, "User deleted", "A user was deleted (soft delete)."),
        new(Types.UserRestored, "User restored", "A deleted user was restored."),
        new(Types.InviteAccepted, "Invite accepted", "Someone accepted an invitation and joined the workspace."),
        new(Types.MemberRemoved, "Member removed", "A member was removed from the workspace."),
        new(Types.MemberLeft, "Member left", "A member left the workspace."),
        new(Types.MemberRoleChanged, "Member role changed", "A member's role in the workspace was changed."),
        new(Types.WorkspaceRenamed, "Workspace renamed", "The workspace was renamed."),
        new(Types.WorkspaceSuspended, "Workspace suspended", "A platform admin suspended the workspace."),
        new(Types.WorkspaceReactivated, "Workspace reactivated", "A platform admin lifted the workspace's suspension."),
    ];

    private static readonly HashSet<string> Keys = All.Select(e => e.Key).ToHashSet(StringComparer.Ordinal);

    /// <summary>True when <paramref name="eventType"/> is a subscribable event type.</summary>
    public static bool IsKnown(string eventType) => Keys.Contains(eventType);

    /// <summary>The event type an activity-log entry becomes, or null when that entry is not a webhook event.</summary>
    public static string? FromActivity(string entityType, string action) => (entityType, action) switch
    {
        ("User", "Created") => Types.UserCreated,
        ("User", "Updated") => Types.UserUpdated,
        ("User", "Deleted") => Types.UserDeleted,
        ("User", "Restored") => Types.UserRestored,
        ("WorkspaceMembership", "InviteAccepted") => Types.InviteAccepted,
        ("WorkspaceMembership", "Removed") => Types.MemberRemoved,
        ("WorkspaceMembership", "Left") => Types.MemberLeft,
        ("WorkspaceMembership", "RoleChanged") => Types.MemberRoleChanged,
        ("Workspace", "Renamed") => Types.WorkspaceRenamed,
        ("Workspace", "WorkspaceSuspended") => Types.WorkspaceSuspended,
        ("Workspace", "WorkspaceReactivated") => Types.WorkspaceReactivated,
        _ => null,
    };
}
