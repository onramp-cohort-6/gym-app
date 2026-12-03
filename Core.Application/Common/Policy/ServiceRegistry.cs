using Core.Application.Common.Interfaces;

namespace Core.Application.Common.Policy;

public sealed class ServiceRegistry(
    IEmailSender emailSender,
    ISmsSender smsSender,
    IWhatsAppSender whatsAppSender,
    IPushNotificationSender pushSender,
    IGoogleTokenValidator googleTokenValidator) : IServiceRegistry
{
    private Task<IReadOnlySet<ServiceKind>>? _active;

    public async Task<bool> IsActiveAsync(ServiceKind service, CancellationToken cancellationToken = default) =>
        (await GetActiveAsync(cancellationToken)).Contains(service);

    public Task<IReadOnlySet<ServiceKind>> GetActiveAsync(CancellationToken cancellationToken = default) =>
        _active ??= ComputeAsync(cancellationToken);

    private async Task<IReadOnlySet<ServiceKind>> ComputeAsync(CancellationToken ct)
    {
        var active = new HashSet<ServiceKind>();
        if (emailSender.DeliversExternally && await emailSender.HasValidSettingsAsync(ct)) active.Add(ServiceKind.Email);
        if (smsSender.DeliversExternally && await smsSender.HasValidSettingsAsync(ct)) active.Add(ServiceKind.Sms);
        if (whatsAppSender.DeliversExternally && await whatsAppSender.HasValidSettingsAsync(ct)) active.Add(ServiceKind.WhatsApp);
        if (pushSender.DeliversExternally && await pushSender.HasValidSettingsAsync(ct)) active.Add(ServiceKind.Push);
        // Not a delivery service, but the same question: is the external provider configured? (a client id is set)
        if (googleTokenValidator.IsConfigured) active.Add(ServiceKind.GoogleSignIn);
        return active;
    }
}
