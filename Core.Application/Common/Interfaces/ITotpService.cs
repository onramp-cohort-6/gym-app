namespace Core.Application.Common.Interfaces;

public interface ITotpService
{
    /// <summary>Generates a new random Base32-encoded TOTP secret.</summary>
    string GenerateSecret();

    /// <summary>Builds the otpauth:// provisioning URI for authenticator apps / QR codes.</summary>
    string BuildProvisioningUri(string secretBase32, string accountEmail);

    /// <summary>Validates a 6-digit code against the secret, allowing a small clock-drift window.</summary>
    bool ValidateCode(string secretBase32, string code);
}
