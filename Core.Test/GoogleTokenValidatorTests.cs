using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Core.Application.Common.Options;
using Core.Infrastructure.Identity;
using Xunit;

namespace Core.Test;

/// <summary>
/// The REAL <see cref="GoogleTokenValidator"/>, offline: its on/off switch, and that anything that is not a
/// genuine Google token is refused without an exception and without a successful result. The signature, issuer,
/// audience and expiry checks themselves are Google's library (<c>GoogleJsonWebSignature</c>), which needs Google's
/// published keys and therefore cannot run in the test suite; that round trip is the manual check in the docs.
/// </summary>
public sealed class GoogleTokenValidatorTests
{
    private static GoogleTokenValidator Create(string clientId) =>
        new(Options.Create(new GoogleSignInOptions { ClientId = clientId }), NullLogger<GoogleTokenValidator>.Instance);

    /// <summary>The shipped default (empty client id) is "off": not configured, no client id to hand out, every token refused.</summary>
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task An_empty_client_id_means_the_validator_is_off(string clientId)
    {
        var validator = Create(clientId);

        Assert.False(validator.IsConfigured);
        Assert.Null(validator.ClientId);
        var result = await validator.ValidateAsync("a.b.c", "test-nonce-0123456789abcdef");
        Assert.Equal("Auth.InvalidExternalToken", result.Error.Code);
    }

    /// <summary>With a client id it is on, and the public id is trimmed.</summary>
    [Fact]
    public void A_client_id_switches_it_on()
    {
        var validator = Create("  abc.apps.googleusercontent.com ");

        Assert.True(validator.IsConfigured);
        Assert.Equal("abc.apps.googleusercontent.com", validator.ClientId);
    }

    /// <summary>A configured validator still refuses when the caller supplies no nonce (the check cannot be skipped).</summary>
    [Fact]
    public async Task An_empty_nonce_is_refused_before_anything_else()
    {
        var result = await Create("abc.apps.googleusercontent.com").ValidateAsync("a.b.c", "");

        Assert.Equal("Auth.InvalidExternalToken", result.Error.Code);
    }

    /// <summary>Malformed tokens are a failure result, never an exception and never a success.</summary>
    [Theory]
    [InlineData("")]
    [InlineData("not-a-jwt")]
    [InlineData("a.b.c")]
    [InlineData("eyJhbGciOiJub25lIn0.eyJzdWIiOiIxIn0.")]
    public async Task Malformed_tokens_are_refused(string token)
    {
        var result = await Create("abc.apps.googleusercontent.com").ValidateAsync(token, "test-nonce-0123456789abcdef");

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.InvalidExternalToken", result.Error.Code);
    }
}
