using Core.Application.Common.Cqrs;

namespace Core.Application.Features.ExternalLogins.Queries.GetMyExternalLogins;

/// <summary>The caller's linked external identities and whether they could unlink one. Read-only, never gated by the capability.</summary>
public sealed record GetMyExternalLoginsQuery : IQuery<ExternalLoginsResponse>;
