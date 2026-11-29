namespace Core.Application.Common.Interfaces;

public interface IPasswordHasher
{
    string HashPassword(string password);
    bool VerifyPassword(string password, string hashedPassword);

    /// <summary>True when the hash was made with an older (weaker) scheme; callers re-hash after a successful login.</summary>
    bool NeedsRehash(string hashedPassword);
}
