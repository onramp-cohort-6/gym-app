using Microsoft.AspNetCore.DataProtection;
using Core.Application.Common.Interfaces;

namespace Core.Infrastructure.Identity;

public sealed class AppIntegrationSecretProtector : IAppIntegrationSecretProtector
{
    private readonly IDataProtector _protector;

    public AppIntegrationSecretProtector(IDataProtectionProvider dataProtectionProvider)
    {
        // NOTE: this purpose string is a Data Protection key-derivation input, not just a
        // label — changing it would make every already-encrypted SecretEncrypted value
        // undecryptable. Never change it once a real secret has been stored under it.
        _protector = dataProtectionProvider.CreateProtector("Core.Infrastructure.Identity.AppIntegrationSecret.v1");
    }

    public string Encrypt(string plaintextSecret) => _protector.Protect(plaintextSecret);

    public string Decrypt(string encryptedSecret) => _protector.Unprotect(encryptedSecret);
}
