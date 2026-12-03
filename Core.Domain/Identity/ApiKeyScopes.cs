namespace Core.Domain.Identity;

/// <summary>
/// The permissions an API key may carry. Deliberately a short, read-only allow-list (Phase 13: "start
/// minimal"): nothing that creates, edits or deletes users, roles, permissions, workspaces or notifications, and
/// nothing about authentication, accounts or MFA can ever be a key scope, whoever the creator is. Widening this
/// list is a security decision and must be paired with opting the matching endpoints in to the API-key scheme.
/// </summary>
public static class ApiKeyScopes
{
    public static IReadOnlyList<PermissionDefinition> Allowed { get; } =
    [
        PermissionCatalog.All.Single(p => p.Name == PermissionCatalog.Names.ActivityRead),
        PermissionCatalog.All.Single(p => p.Name == PermissionCatalog.Names.ChangelogRead),
    ];

    public static bool IsAllowed(string scope) =>
        Allowed.Any(p => string.Equals(p.Name, scope, StringComparison.OrdinalIgnoreCase));
}
