using Core.Application.Common.Cqrs;

namespace Core.Application.Features.ApiKeys.Commands.RevokeApiKey;

/// <summary>
/// Revokes a key of the caller's session workspace: from the next request on it is refused (the key row is read
/// on every call). The row is kept (status Revoked) for the audit trail. Deliberately not behind the
/// <c>apiKeys</c> feature: switching the feature off must never stop an admin from killing a key.
/// Platform admin or Admin-level member (<c>WorkspaceAdminGuard</c>); never an API-key caller.
/// </summary>
public sealed record RevokeApiKeyCommand(Guid ApiKeyId) : ICommand;
