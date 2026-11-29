namespace Core.Application.Common.Interfaces;

/// <summary>
/// Encrypts/decrypts TOTP secrets at rest (not hashed — the raw secret must be recoverable
/// to validate codes on every login). Backed by ASP.NET Core Data Protection, persisted to
/// the database so the key ring survives restarts/redeploys.
/// </summary>
public interface ITotpSecretProtector
{
    string Encrypt(string plaintextSecret);
    string Decrypt(string encryptedSecret);
}
