using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;

namespace Core.Application.Features.ApiKeys.Queries.GetApiKeyScopes;

/// <summary>
/// The scopes an API key may have (the read-only allow-list), each marked with whether the caller holds it and so
/// may grant it. Platform admin or Admin-level member; never an API-key caller.
/// </summary>
[RequiresFeature(FeatureRegistry.Keys.ApiKeys)]
public sealed record GetApiKeyScopesQuery : IQuery<List<ApiKeyScopeResponse>>;
