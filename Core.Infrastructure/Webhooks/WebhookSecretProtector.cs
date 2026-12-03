using Microsoft.AspNetCore.DataProtection;
using Core.Application.Common.Interfaces;

namespace Core.Infrastructure.Webhooks;

public sealed class WebhookSecretProtector : IWebhookSecretProtector
{
    private readonly IDataProtector _protector;

    public WebhookSecretProtector(IDataProtectionProvider dataProtectionProvider)
    {
        // NOTE: a Data Protection key-derivation input, not a label — changing it makes every stored
        // webhook secret undecryptable. Never change it once a real secret has been stored under it.
        _protector = dataProtectionProvider.CreateProtector("Core.Infrastructure.Webhooks.WebhookSecret.v1");
    }

    public string Encrypt(string plaintextSecret) => _protector.Protect(plaintextSecret);

    public string Decrypt(string encryptedSecret) => _protector.Unprotect(encryptedSecret);
}
