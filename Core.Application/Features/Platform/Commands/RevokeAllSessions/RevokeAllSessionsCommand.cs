using Core.Application.Common.Cqrs;
using Core.Application.Features.Auth.Queries.Login;

namespace Core.Application.Features.Platform.Commands.RevokeAllSessions;

/// <summary>
/// Platform-admin emergency command: revokes every refresh token of every user, stores
/// <c>AppSettings.TokensValidAfter</c> so JWT validation rejects access tokens issued
/// before the cutoff, broadcasts the revocation to realtime clients, and returns a fresh
/// token pair for the caller — re-authenticated with password (+ MFA code when enabled).
/// </summary>
public sealed record RevokeAllSessionsCommand(string Password, string? Code) : ICommand<AuthTokenResponse>;
