using Core.Application.Common.Interfaces;

namespace Core.Test.Infrastructure;

/// <summary>Decorates the real hasher and counts verify calls — the seam the login-timing
/// tests use to assert that every failure path runs exactly one hash verification.</summary>
public sealed class CountingPasswordHasher(IPasswordHasher inner) : IPasswordHasher
{
    public int VerifyCalls { get; private set; }

    public string HashPassword(string password) => inner.HashPassword(password);

    public bool NeedsRehash(string hashedPassword) => inner.NeedsRehash(hashedPassword);

    public bool VerifyPassword(string password, string hashedPassword)
    {
        VerifyCalls++;
        return inner.VerifyPassword(password, hashedPassword);
    }
}
