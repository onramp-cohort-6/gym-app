using Core.Domain.Common;

namespace Core.Domain.Identity;

/// <summary>
/// A per-workspace API key (Phase 13): a server-to-server credential for a project's backend or an external
/// integration, separate from user JWTs. Only the SHA-256 hash of the key is stored (like a refresh token); the
/// plaintext is shown once, at creation, and can never be read back. <see cref="Prefix"/> is the public,
/// non-secret start of the key, kept so an admin can recognise it in a list.
/// <para>
/// A key never carries more than <see cref="Scopes"/> (a subset of <see cref="ApiKeyScopes.Allowed"/>) and, at
/// use, never more than its creator still holds in this workspace: it acts as the workspace with those
/// permissions and is never a user session, a platform admin or a workspace admin.
/// </para>
/// </summary>
public sealed class ApiKey : AuditableEntity
{
    public Guid WorkspaceId { get; set; }
    public Workspace Workspace { get; set; } = null!;

    /// <summary>A label the admin chose ("Billing sync"); not unique.</summary>
    public string Name { get; set; } = null!;

    /// <summary>The first characters of the key (e.g. <c>wsk_1a2b3c4d</c>) — public, for display and log correlation only.</summary>
    public string Prefix { get; set; } = null!;

    /// <summary>SHA-256 (hex) of the full key. The key itself is never stored.</summary>
    public string KeyHash { get; set; } = null!;

    /// <summary>Comma-separated permission names (a subset of <see cref="ApiKeyScopes.Allowed"/>); use <see cref="ScopeList"/>.</summary>
    public string Scopes { get; set; } = string.Empty;

    /// <summary>The user who minted the key. The key's reach is further capped by what this user still holds in the workspace.</summary>
    public Guid CreatedByUserId { get; set; }

    public DateTimeOffset? ExpiresAt { get; set; }

    public DateTimeOffset? LastUsedAt { get; set; }
    public string? LastUsedIp { get; set; }

    public DateTimeOffset? RevokedAt { get; set; }
    public Guid? RevokedByUserId { get; set; }

    public IReadOnlyList<string> ScopeList =>
        Scopes.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    public bool IsRevoked => RevokedAt is not null;

    public bool IsExpired(DateTimeOffset now) => ExpiresAt is not null && ExpiresAt <= now;

    /// <summary>Active, Revoked or Expired — revoked wins over expired.</summary>
    public string StatusAt(DateTimeOffset now) => IsRevoked ? "Revoked" : IsExpired(now) ? "Expired" : "Active";
}
