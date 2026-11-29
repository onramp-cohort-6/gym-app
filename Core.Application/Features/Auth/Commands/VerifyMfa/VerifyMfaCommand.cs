using Core.Application.Common.Cqrs;
using Core.Application.Common.Policy;
using Core.Application.Features.Auth.Queries.Login;
using Core.Domain.Identity;

namespace Core.Application.Features.Auth.Commands.VerifyMfa;

public sealed record VerifyMfaCommand(string? ChallengeToken, string? Code, MfaChannel Channel = MfaChannel.Totp) : ICommand<AuthTokenResponse>, ICapabilityRequest
{
    public Capability? GetRequiredCapability() => CapabilityMap.ForMfaChannel(Channel);
}
