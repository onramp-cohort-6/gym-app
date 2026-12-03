using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;

namespace Core.Application.Features.ApiKeys.Commands.CreateApiKey;

/// <summary>
/// Mints an API key for the caller's session workspace and returns the plaintext key ONCE. Platform admin or
/// Admin-level member (<c>WorkspaceAdminGuard</c>); never available to an API-key caller or inside a support
/// session. Scopes must come from <c>ApiKeyScopes.Allowed</c> and be permissions the caller holds themselves.
/// <c>ExpiresInDays</c> (1-730) is optional; a key without it never expires.
/// </summary>
[RequiresFeature(FeatureRegistry.Keys.ApiKeys)]
public sealed record CreateApiKeyCommand(string Name, IReadOnlyList<string> Scopes, int? ExpiresInDays)
    : ICommand<CreatedApiKeyResponse>, IForbiddenInSupportSession;
