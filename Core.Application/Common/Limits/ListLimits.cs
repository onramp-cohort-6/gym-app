namespace Core.Application.Common.Limits;

/// <summary>
/// Hard ceilings for admin lists that are returned whole (no page parameters). They exist so one tenant or one
/// careless client cannot make a single request read an unbounded table; they are far above what a real deployment
/// shows in one screen. A list that reaches its ceiling is silently cut at it, so a screen that can legitimately
/// grow past one of these needs real paging first (see docs/security-checkup.md, finding 13).
/// </summary>
public static class ListLimits
{
    /// <summary>Workspaces in the platform console (and the workspaces a non-admin belongs to).</summary>
    public const int Workspaces = 1000;

    /// <summary>Members of one workspace in the admin members list.</summary>
    public const int WorkspaceMembers = 1000;

    /// <summary>Roles in the role list (global templates plus every custom role the caller may see).</summary>
    public const int Roles = 2000;

    /// <summary>Open invites of one workspace.</summary>
    public const int OpenInvites = 500;

    /// <summary>API keys of one workspace, newest first (active, expired and revoked history together).</summary>
    public const int ApiKeys = 200;
}
