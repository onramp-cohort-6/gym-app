using System.Security.Cryptography;
using Core.Application.Common.Interfaces;

namespace Core.Infrastructure.Identity;

/// <summary>
/// Provides secure password hashing and verification using PBKDF2.
/// 
/// How it works (The "Magic Sprinkles" Logic):
/// 1. Hashing: Generates a unique 16-byte random 'Salt' for every password. 
///    It mixes the password + salt 600,000 times using SHA256 to create a 'Hash'.
///    The final result stored is: [Version Byte (2; 1 = legacy 100k, rehashed on login)] + [Salt (16)] + [Hash (32)].
///    
/// 2. Verification: Since we store the 'Salt' inside the final string, 
///    we extract it first, then re-hash the provided password with that SAME salt.
///    If the new hash matches the stored one, the password is correct.
/// </summary>
public sealed class PasswordHasher : IPasswordHasher
{
    private const int SaltSize = 128 / 8;
    private const int KeySize = 256 / 8;
    private const int LegacyIterations = 100_000;   // version 0x01
    private const int Iterations = 600_000;         // version 0x02 (OWASP guidance for PBKDF2-HMAC-SHA256)
    private const byte LegacyVersion = 0x01;
    private const byte CurrentVersion = 0x02;
    private static readonly HashAlgorithmName HashAlgorithm = HashAlgorithmName.SHA256;

    public string HashPassword(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var subkey = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithm, KeySize);
        var outputBytes = new byte[1 + SaltSize + KeySize];
        outputBytes[0] = CurrentVersion;
        Buffer.BlockCopy(salt, 0, outputBytes, 1, SaltSize);
        Buffer.BlockCopy(subkey, 0, outputBytes, 1 + SaltSize, KeySize);
        return Convert.ToBase64String(outputBytes);
    }

    public bool VerifyPassword(string password, string hashedPassword)
    {
        var decoded = Convert.FromBase64String(hashedPassword);
        if (decoded.Length != 1 + SaltSize + KeySize || (decoded[0] != LegacyVersion && decoded[0] != CurrentVersion))
            return false;
        var iterations = decoded[0] == CurrentVersion ? Iterations : LegacyIterations;

        var salt = new byte[SaltSize];
        Buffer.BlockCopy(decoded, 1, salt, 0, SaltSize);
        var expectedSubkey = new byte[KeySize];
        Buffer.BlockCopy(decoded, 1 + SaltSize, expectedSubkey, 0, KeySize);

        var actualSubkey = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithm, KeySize);
        return CryptographicOperations.FixedTimeEquals(actualSubkey, expectedSubkey);
    }

    public bool NeedsRehash(string hashedPassword)
    {
        try
        {
            var decoded = Convert.FromBase64String(hashedPassword);
            return decoded.Length > 0 && decoded[0] != CurrentVersion;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
