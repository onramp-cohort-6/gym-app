using System.Text;
using Microsoft.Extensions.Options;

namespace Core.Application.Common.Options;

/// <summary>
/// Startup guard for <see cref="JwtOptions"/> — a project copied from this template must never
/// run on a missing, undersized, or publicly known signing key, because every token it issues
/// would then be forgeable. Runs in every environment via <c>ValidateOnStart()</c>.
/// </summary>
public sealed class JwtOptionsValidator(bool isDevelopment) : IValidateOptions<JwtOptions>
{
    public ValidateOptionsResult Validate(string? name, JwtOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.Key))
        {
            return ValidateOptionsResult.Fail(
                "Jwt:Key is not set. Set the Jwt__Key environment variable to a random key of at " +
                "least 32 bytes (e.g. 'openssl rand -base64 48').");
        }

        if (options.Key == JwtOptions.LegacyPlaceholderKey)
        {
            return ValidateOptionsResult.Fail(
                "Jwt:Key is the placeholder that used to ship in this template's appsettings.json " +
                "— it is public knowledge, so anyone can forge tokens with it. Set Jwt__Key to a " +
                "unique random key.");
        }

        if (options.Key == JwtOptions.DevelopmentKey && !isDevelopment)
        {
            return ValidateOptionsResult.Fail(
                "Jwt:Key is the development-only key committed in appsettings.Development.json. " +
                "Outside Development, set Jwt__Key to a unique random key.");
        }

        if (Encoding.UTF8.GetByteCount(options.Key) < JwtOptions.MinKeyLengthBytes)
        {
            return ValidateOptionsResult.Fail(
                $"Jwt:Key must be at least {JwtOptions.MinKeyLengthBytes} bytes of UTF-8 " +
                "(HMAC-SHA256 minimum). Set Jwt__Key to a longer random key.");
        }

        if (string.IsNullOrWhiteSpace(options.Issuer))
        {
            return ValidateOptionsResult.Fail(
                "Jwt:Issuer is not set. Set Jwt__Issuer to a non-empty issuer name.");
        }

        if (string.IsNullOrWhiteSpace(options.Audience))
        {
            return ValidateOptionsResult.Fail(
                "Jwt:Audience is not set. Set Jwt__Audience to a non-empty audience name.");
        }

        return ValidateOptionsResult.Success;
    }
}
