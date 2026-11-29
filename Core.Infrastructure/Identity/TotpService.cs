using Microsoft.Extensions.Configuration;
using OtpNet;
using Core.Application.Common.Interfaces;

namespace Core.Infrastructure.Identity;

public sealed class TotpService(IConfiguration configuration) : ITotpService
{
    private const int SecretLengthBytes = 20;

    public string GenerateSecret() =>
        Base32Encoding.ToString(KeyGeneration.GenerateRandomKey(SecretLengthBytes));

    public string BuildProvisioningUri(string secretBase32, string accountEmail)
    {
        var issuer = configuration["Jwt:Issuer"] ?? "CoreStarter";
        var encodedIssuer = Uri.EscapeDataString(issuer);
        var encodedLabel = Uri.EscapeDataString($"{issuer}:{accountEmail}");
        var encodedSecret = Uri.EscapeDataString(secretBase32);

        return $"otpauth://totp/{encodedLabel}?secret={encodedSecret}&issuer={encodedIssuer}&algorithm=SHA1&digits=6&period=30";
    }

    public bool ValidateCode(string secretBase32, string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            return false;

        var totp = new Totp(Base32Encoding.ToBytes(secretBase32));
        return totp.VerifyTotp(code, out _, VerificationWindow.RfcSpecifiedNetworkDelay);
    }
}
