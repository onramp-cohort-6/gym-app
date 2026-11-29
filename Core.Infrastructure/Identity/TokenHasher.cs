using System.Security.Cryptography;
using System.Text;
using Core.Application.Common.Interfaces;

namespace Core.Infrastructure.Identity;

public sealed class TokenHasher : ITokenHasher
{
    public string Hash(string token)
    {
        var bytes = Encoding.UTF8.GetBytes(token);
        var hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash);
    }
}
