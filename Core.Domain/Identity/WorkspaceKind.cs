namespace Core.Domain.Identity;

/// <summary>
/// What kind of organisation a <see cref="Workspace"/> is. Fixed at creation — there is
/// deliberately no update path: a Personal organisation (created by public sign-up) can
/// never become Managed, or vice versa.
/// </summary>
public enum WorkspaceKind
{
    /// <summary>Created by a public sign-up — the person owns it.</summary>
    Personal = 0,

    /// <summary>Created by the platform admin for a client organisation.</summary>
    Managed = 1,
}
