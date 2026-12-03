using Core.Application.Common.Cqrs;
using Core.Application.Common.Policy;
using Core.Domain.Identity;

namespace Core.Application.Features.Account.Commands.EnableMfa;

public sealed record EnableMfaCommand(MfaChannel Channel) : ICommand<EnableMfaResponse>, IRequireVerifiedEmail, ICapabilityRequest, IForbiddenInSupportSession
{
    public Capability? GetRequiredCapability() => CapabilityMap.ForMfaChannel(Channel);
}

/// <summary>
/// <c>Secret</c>/<c>ProvisioningUri</c> are populated for <see cref="MfaChannel.Totp"/> only.
/// <c>RequiresConfirmation</c> tells the client whether a <c>ConfirmMfaCommand</c> call is still
/// needed (Totp/Sms/WhatsApp) or the channel is already active (Email/Push).
/// <c>RecoveryCodes</c> carries a freshly issued set, once, only when an immediately-active channel
/// (Email/Push) was the first one switched on and the user had no unused codes yet.
/// </summary>
public sealed record EnableMfaResponse(
    bool RequiresConfirmation,
    string? Secret = null,
    string? ProvisioningUri = null,
    IReadOnlyList<string>? RecoveryCodes = null);
