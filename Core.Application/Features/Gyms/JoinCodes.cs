using System.Security.Cryptography;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Gyms;

namespace Core.Application.Features.Gyms;

/// <summary>Generation and normalisation of gym join codes and check-in QR tokens.</summary>
public static class JoinCodes
{
    // No 0, O, 1, I or L: the code is read aloud and typed by hand.
    private const string Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
    public const int Length = 8;
    private const int MaxAttempts = 8;

    /// <summary>Trims and upper-cases what a person typed.</summary>
    public static string Normalize(string? code) => (code ?? string.Empty).Trim().ToUpperInvariant();

    /// <summary>A random code of <see cref="Length"/> characters (cryptographic random).</summary>
    public static string Generate() => Generate(Length);

    /// <summary>A member's personal invite code: longer than a gym code, so the two never clash.</summary>
    public static string GenerateInviteCode() => Generate(MemberProfile.InviteCodeLength);

    private static string Generate(int length)
        => string.Create(length, 0, static (span, _) =>
        {
            for (var i = 0; i < span.Length; i++)
                span[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
        });

    /// <summary>A code no gym uses yet; null after too many collisions (practically never).</summary>
    public static async Task<string?> GenerateUniqueAsync(IGymRepository gyms, CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < MaxAttempts; attempt++)
        {
            var code = Generate();
            if (!await gyms.JoinCodeExistsAsync(code, cancellationToken))
                return code;
        }

        return null;
    }

    /// <summary>The secret printed in a check-in QR code: 32 random bytes, URL-safe.</summary>
    public static string GenerateQrToken()
        => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
