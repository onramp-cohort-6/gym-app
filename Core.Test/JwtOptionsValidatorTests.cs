using Microsoft.Extensions.Options;
using Core.Application.Common.Options;
using Xunit;

namespace Core.Test;

/// <summary>
/// Plain unit tests (no database) for <see cref="JwtOptionsValidator"/> — the startup guard
/// (wired in <c>Program.cs</c> via <c>ValidateOnStart</c>) that refuses to boot on a missing,
/// undersized, or publicly known JWT signing key.
/// </summary>
public sealed class JwtOptionsValidatorTests
{
    private static JwtOptions ValidOptions(string? key = null, string? issuer = null, string? audience = null) => new()
    {
        Key = key ?? new string('k', 48),
        Issuer = issuer ?? "core-test",
        Audience = audience ?? "core-test"
    };

    private static ValidateOptionsResult Validate(JwtOptions options, bool isDevelopment = false)
        => new JwtOptionsValidator(isDevelopment).Validate(Options.DefaultName, options);

    [Fact]
    public void Empty_key_fails()
    {
        var result = Validate(ValidOptions(key: ""));

        Assert.True(result.Failed);
        Assert.Contains("Jwt__Key", result.FailureMessage);
    }

    [Fact]
    public void Key_shorter_than_32_bytes_fails()
    {
        var result = Validate(ValidOptions(key: new string('k', 31)));

        Assert.True(result.Failed);
        Assert.Contains("Jwt__Key", result.FailureMessage);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Legacy_placeholder_key_fails_in_every_environment(bool isDevelopment)
    {
        var result = Validate(ValidOptions(key: "SuperSecretKey_ReplaceWithProductionValue123!"), isDevelopment);

        Assert.True(result.Failed);
        Assert.Contains("Jwt__Key", result.FailureMessage);
    }

    [Fact]
    public void Development_key_outside_development_fails()
    {
        var result = Validate(ValidOptions(key: JwtOptions.DevelopmentKey), isDevelopment: false);

        Assert.True(result.Failed);
        Assert.Contains("Jwt__Key", result.FailureMessage);
    }

    [Fact]
    public void Development_key_in_development_passes()
    {
        var result = Validate(ValidOptions(key: JwtOptions.DevelopmentKey), isDevelopment: true);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public void Random_48_byte_key_in_production_passes()
    {
        var result = Validate(ValidOptions(key: Convert.ToBase64String(Guid.NewGuid().ToByteArray()) + new string('x', 24)), isDevelopment: false);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public void Missing_issuer_fails()
    {
        var result = Validate(ValidOptions(issuer: ""));

        Assert.True(result.Failed);
    }

    [Fact]
    public void Missing_audience_fails()
    {
        var result = Validate(ValidOptions(audience: ""));

        Assert.True(result.Failed);
    }
}
