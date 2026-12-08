namespace Core.Application.Common.Interfaces;

/// <summary>
/// The workspace the global tenancy query filter uses for the current scope (request or job).
/// Fail closed: with no workspace and no bypass, a gym-scoped query returns no rows.
/// There is no silent platform-admin bypass: a platform admin is filtered by the session workspace
/// like everybody else; cross-gym reads must call <see cref="Bypass"/> and say why.
/// </summary>
public interface ITenantScope
{
    /// <summary>The workspace rows are limited to, or null when none was set yet.</summary>
    Guid? WorkspaceId { get; }

    /// <summary>True while a <see cref="Bypass"/> scope is open.</summary>
    bool IsBypassed { get; }

    /// <summary>
    /// Sets the workspace. Called by <c>CallerContextService</c> only after the membership was
    /// validated, and by background jobs that work for one gym at a time.
    /// </summary>
    void UseWorkspace(Guid workspaceId);

    /// <summary>Turns the filter off until the result is disposed. The reason is logged.</summary>
    IDisposable Bypass(string reason);
}
