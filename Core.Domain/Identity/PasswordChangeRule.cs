namespace Core.Domain.Identity;

/// <summary>
/// The one place that decides whether a user must choose a new password now. Pure, so the
/// truth table is unit-tested without a database.
/// </summary>
public static class PasswordChangeRule
{
    /// <param name="mustChangePassword">The user's own flag (set by an admin create or reset in a Managed organisation).</param>
    /// <param name="passwordChangedAt">When the password was last set; null = unknown.</param>
    /// <param name="sessionWorkspaceKind">Kind of the workspace the session is in.</param>
    /// <param name="requiredSince">That workspace's "password change required since", if any.</param>
    public static bool IsRequired(
        bool mustChangePassword,
        DateTimeOffset? passwordChangedAt,
        WorkspaceKind sessionWorkspaceKind,
        DateTimeOffset? requiredSince)
    {
        if (mustChangePassword)
            return true;

        // Personal organisations are never forced by the organisation date.
        if (sessionWorkspaceKind != WorkspaceKind.Managed || requiredSince is null)
            return false;

        // Unknown change date is NOT older than the requirement (existing accounts are never
        // surprised by the migration); an owner who wants them rotated resets them explicitly.
        return passwordChangedAt is not null && passwordChangedAt < requiredSince;
    }
}
