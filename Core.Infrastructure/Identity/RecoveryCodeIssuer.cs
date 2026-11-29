using System.Security.Cryptography;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Infrastructure.Identity;

public sealed class RecoveryCodeIssuer(ITokenHasher tokenHasher, IRecoveryCodeRepository recoveryCodeRepository) : IRecoveryCodeIssuer
{
    private const int RecoveryCodeCount = 8;

    public IReadOnlyList<string> IssueNewSet(Guid userId)
    {
        var rawCodes = new List<string>(RecoveryCodeCount);
        var entities = new List<RecoveryCode>(RecoveryCodeCount);

        for (var i = 0; i < RecoveryCodeCount; i++)
        {
            var raw = Convert.ToHexString(RandomNumberGenerator.GetBytes(5));
            rawCodes.Add(raw);
            entities.Add(new RecoveryCode
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                CodeHash = tokenHasher.Hash(raw)
            });
        }

        recoveryCodeRepository.AddRange(entities);
        return rawCodes;
    }
}
