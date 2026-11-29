using Core.Application.Common.Cqrs;
using Core.Application.Common.Policy;
using Core.Domain.Identity;

namespace Core.Application.Features.Account.Commands.ConfirmMfa;

public sealed record ConfirmMfaCommand(MfaChannel Channel, string? Code) : ICommand<ConfirmMfaResponse>, IRequireVerifiedEmail, ICapabilityRequest, IForbiddenInSupportSession
{
    public Capability? GetRequiredCapability() => CapabilityMap.ForMfaChannel(Channel);
}

/// <summary>Empty when the user already had an unused recovery-code set from a previously confirmed channel.</summary>
public sealed record ConfirmMfaResponse(IReadOnlyList<string> RecoveryCodes);
