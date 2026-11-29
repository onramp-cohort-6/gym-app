namespace Core.Application.Common.Interfaces;

/// <summary>
/// Encrypts/decrypts <see cref="Domain.Identity.AppIntegration.SecretEncrypted"/> at rest —
/// same Data Protection mechanism as <c>ITotpSecretProtector</c>, distinct purpose string so
/// the two key spaces never collide.
/// </summary>
public interface IAppIntegrationSecretProtector
{
    string Encrypt(string plaintextSecret);
    string Decrypt(string encryptedSecret);
}
