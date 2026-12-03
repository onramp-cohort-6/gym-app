using Core.Domain.Identity;

namespace Core.Application.Features.ApiKeys;

/// <summary>One key as listed to a workspace admin. The key itself and its hash are never part of a response.</summary>
public sealed record ApiKeySummaryResponse(
    Guid Id,
    string Name,
    string Prefix,
    IReadOnlyList<string> Scopes,
    string Status,
    DateTimeOffset CreatedAt,
    Guid CreatedByUserId,
    string? CreatedByName,
    DateTimeOffset? ExpiresAt,
    DateTimeOffset? LastUsedAt,
    string? LastUsedIp,
    DateTimeOffset? RevokedAt)
{
    public static ApiKeySummaryResponse From(ApiKey key, string? createdByName, DateTimeOffset now) => new(
        key.Id, key.Name, key.Prefix, key.ScopeList, key.StatusAt(now), key.CreatedAt, key.CreatedByUserId,
        createdByName, key.ExpiresAt, key.LastUsedAt, key.LastUsedIp, key.RevokedAt);
}

/// <summary>The one and only time the plaintext key is returned: at creation. It cannot be recovered afterwards.</summary>
public sealed record CreatedApiKeyResponse(ApiKeySummaryResponse ApiKey, string Key);

/// <summary>A permission a key may carry; <c>CanGrant</c> is false when the caller does not hold it themselves.</summary>
public sealed record ApiKeyScopeResponse(string Name, string Description, bool CanGrant);

/// <summary>What the calling key is: returned by <c>GET /api/v1/api-key/me</c> so an integration can verify its credential.</summary>
public sealed record CurrentApiKeyResponse(
    Guid ApiKeyId,
    Guid WorkspaceId,
    string Name,
    string Prefix,
    IReadOnlyList<string> Permissions,
    DateTimeOffset? ExpiresAt);
