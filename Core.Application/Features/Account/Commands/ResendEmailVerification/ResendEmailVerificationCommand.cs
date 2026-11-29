using Core.Application.Common.Cqrs;
using Core.Application.Common.Policy;

namespace Core.Application.Features.Account.Commands.ResendEmailVerification;

[RequiresCapability(Capability.EmailVerification)]
public sealed record ResendEmailVerificationCommand : ICommand, IAllowDuringEmailVerification;
