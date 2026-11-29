using Core.Application.Common.Cqrs;
using Core.Application.Common.Policy;
using Core.Domain.Identity;

namespace Core.Application.Features.Auth.Commands.SendMfaCode;

public sealed record SendMfaCodeCommand(string? ChallengeToken, MfaChannel Channel) : ICommand, ICapabilityRequest
{
    public Capability? GetRequiredCapability() => CapabilityMap.ForMfaChannel(Channel);
}
