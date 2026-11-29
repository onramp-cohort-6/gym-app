using Microsoft.AspNetCore.DataProtection;
using Core.Application.Common.Interfaces;

namespace Core.Infrastructure.Identity;

public sealed class TotpSecretProtector : ITotpSecretProtector
{
    private readonly IDataProtector _protector;

    public TotpSecretProtector(IDataProtectionProvider dataProtectionProvider)
    {
        // NOTE: this purpose string is a Data Protection key-derivation input, not just a label —
        // changing it would make every already-encrypted TotpSecretEncrypted value undecryptable.
        // Kept exactly as it was under the old TwoFactorSecretProtector name.
        _protector = dataProtectionProvider.CreateProtector("Core.Infrastructure.Identity.TwoFactorSecret.v1");
    }

    public string Encrypt(string plaintextSecret) => _protector.Protect(plaintextSecret);

    public string Decrypt(string encryptedSecret) => _protector.Unprotect(encryptedSecret);
}
