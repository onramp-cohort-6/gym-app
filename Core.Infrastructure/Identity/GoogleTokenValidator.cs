using Google.Apis.Auth;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Options;
using Core.Domain.Identity;

namespace Core.Infrastructure.Identity;

/// <summary>
/// The real Google ID-token validator. All the cryptography is Google's own library
/// (<see cref="GoogleJsonWebSignature"/>): it downloads and caches Google's published signing keys, verifies the
/// RS256 signature, requires the issuer to be <c>accounts.google.com</c>/<c>https://accounts.google.com</c>,
/// requires the audience to be exactly the configured client id (a token minted for any other app is refused, which
/// is what stops one app's token from signing in to another), and rejects expired / not-yet-valid tokens. The
/// validator reports <c>email_verified</c>; it does not decide what an unverified email may do.
/// With no client id configured it is "off": <see cref="IsConfigured"/> is false and nothing ever calls Google.
/// </summary>
public sealed class GoogleTokenValidator(
    IOptions<GoogleSignInOptions> options,
    ILogger<GoogleTokenValidator> logger) : IGoogleTokenValidator
{
    private readonly string? _clientId = string.IsNullOrWhiteSpace(options.Value.ClientId) ? null : options.Value.ClientId.Trim();

    public bool IsConfigured => _clientId is not null;

    public string? ClientId => _clientId;

    public async Task<Result<ExternalIdentity>> ValidateAsync(string idToken, CancellationToken cancellationToken = default)
    {
        if (_clientId is null || string.IsNullOrWhiteSpace(idToken))
            return Invalid();

        try
        {
            var payload = await GoogleJsonWebSignature.ValidateAsync(
                idToken,
                new GoogleJsonWebSignature.ValidationSettings { Audience = [_clientId] });

            if (string.IsNullOrWhiteSpace(payload.Subject))
                return Invalid();

            return Result<ExternalIdentity>.Success(new ExternalIdentity(
                ExternalProviders.Google,
                payload.Subject,
                payload.Email,
                payload.EmailVerified,
                payload.GivenName,
                payload.FamilyName));
        }
        catch (InvalidJwtException ex)
        {
            // Forged, expired, wrong audience or issuer. The reason stays in the log, never in the answer.
            logger.LogWarning("Google ID token rejected — {Reason}", ex.Message);
            return Invalid();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Google's key endpoint unreachable, malformed input: fail closed, same answer.
            logger.LogError(ex, "Google ID token could not be validated");
            return Invalid();
        }
    }

    private static Result<ExternalIdentity> Invalid() =>
        Result<ExternalIdentity>.Failure(Error.Unauthorized("Auth.InvalidExternalToken", "The Google sign-in could not be verified."));
}
