namespace Core.Application.Common.Interfaces;

/// <summary>
/// Validates a Google ID token (the JWT Google Identity Services hands to the browser) and returns the verified
/// identity inside it. The real implementation checks the RS256 signature against Google's published keys, the
/// issuer, the audience (must be the configured client id), and the expiry; tests substitute a fake.
/// Whether the token's EMAIL is verified is reported, not enforced here: the callers decide what an unverified
/// email may do (nothing).
/// </summary>
public interface IGoogleTokenValidator
{
    /// <summary>True when a client id is configured, i.e. Google sign-in is switched on. Never calls Google.</summary>
    bool IsConfigured { get; }

    /// <summary>The configured Web client id (public), or <c>null</c> when <see cref="IsConfigured"/> is false.</summary>
    string? ClientId { get; }

    /// <summary>
    /// A failure (never an exception) for a token that is malformed, forged, expired, issued by someone else or for
    /// another audience: 401 <c>Auth.InvalidExternalToken</c>.
    /// </summary>
    Task<Result<ExternalIdentity>> ValidateAsync(string idToken, CancellationToken cancellationToken = default);
}

/// <summary>The verified contents of an external ID token.</summary>
/// <param name="Provider">Lower-case provider code (see <c>ExternalProviders</c>).</param>
/// <param name="Subject">The provider's stable user id (Google <c>sub</c>).</param>
/// <param name="Email">The provider's email for the person; never trusted unless <paramref name="EmailVerified"/>.</param>
/// <param name="EmailVerified">The provider's <c>email_verified</c> claim.</param>
public sealed record ExternalIdentity(
    string Provider,
    string Subject,
    string? Email,
    bool EmailVerified,
    string? FirstName,
    string? LastName);
