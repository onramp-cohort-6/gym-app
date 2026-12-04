using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Domain.Identity;

namespace Core.Test;

/// <summary>
/// Test double for <see cref="IGoogleTokenValidator"/>. The "ID token" is just a description of the identity it
/// stands for, built with <see cref="Token"/>; anything else (including the literal <c>forged</c>) is refused exactly
/// like a token whose signature, audience, expiry or nonce check failed. No network, no keys.
/// </summary>
internal sealed class FakeGoogleTokenValidator : IGoogleTokenValidator
{
    public const string TestClientId = "test-client.apps.googleusercontent.test";

    /// <summary>The nonce a well-behaved test client sends; <see cref="Token"/> embeds it unless told otherwise.</summary>
    public const string TestNonce = "test-nonce-0123456789abcdef";

    public bool Active { get; init; } = true;
    public bool IsConfigured => Active;
    public string? ClientId => Active ? TestClientId : null;

    /// <summary>Builds a token for the identity (<c>sub</c>, email, <c>email_verified</c>, given and family name).</summary>
    public static string Token(string subject, string? email, bool emailVerified = true, string? first = "Gina", string? last = "Google", string? nonce = TestNonce)
        => $"fake|{subject}|{email}|{(emailVerified ? 1 : 0)}|{first}|{last}|{nonce}";

    public Task<Result<ExternalIdentity>> ValidateAsync(string idToken, string expectedNonce, CancellationToken cancellationToken = default)
    {
        var parts = idToken.Split('|');
        if (!Active || parts.Length != 7 || parts[0] != "fake" || parts[1].Length == 0
            || string.IsNullOrEmpty(expectedNonce) || parts[6] != expectedNonce)
        {
            return Task.FromResult(Result<ExternalIdentity>.Failure(
                Error.Unauthorized("Auth.InvalidExternalToken", "The Google sign-in could not be verified.")));
        }

        return Task.FromResult(Result<ExternalIdentity>.Success(new ExternalIdentity(
            ExternalProviders.Google,
            parts[1],
            parts[2].Length == 0 ? null : parts[2],
            parts[3] == "1",
            parts[4].Length == 0 ? null : parts[4],
            parts[5].Length == 0 ? null : parts[5])));
    }
}
