using Core.Application.Common.Cqrs;

namespace Core.Application.Features.ApiKeys.Queries.GetCurrentApiKey;

/// <summary>
/// "Who am I" for an integration: the workspace, name, prefix, effective permissions and expiry of the API key
/// that signed the request. Answers 403 <c>ApiKey.NotAnApiKeyCall</c> to a user token.
/// </summary>
public sealed record GetCurrentApiKeyQuery : IQuery<CurrentApiKeyResponse>;
