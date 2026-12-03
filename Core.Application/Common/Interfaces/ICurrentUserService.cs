namespace Core.Application.Common.Interfaces;

public interface ICurrentUserService
{
    Guid? UserId { get; }
    string? Email { get; }

    /// <summary>The "sid" claim of the current access token, if present.</summary>
    Guid? SessionId { get; }

    /// <summary>The "workspace_id" claim of the current access token — the session's current workspace.</summary>
    Guid? WorkspaceId { get; }

    /// <summary>True when the access token is a support-session token (S6): a platform admin or support user acting as a chosen role in an organisation.</summary>
    bool IsSupportSession { get; }

    /// <summary>The role the support session acts as (<c>acting_role</c> claim).</summary>
    Guid? ActingRoleId { get; }

    /// <summary>The <c>api_key_id</c> claim, present only on a principal built by the API-key authentication handler (Phase 13); null for every user token.</summary>
    Guid? ApiKeyId { get; }

    /// <summary>Caller's IP, read from the connection — available even pre-authentication (login/refresh).</summary>
    string? IpAddress { get; }

    /// <summary>Caller's User-Agent header, read from the request — available pre-authentication.</summary>
    string? UserAgent { get; }
}
