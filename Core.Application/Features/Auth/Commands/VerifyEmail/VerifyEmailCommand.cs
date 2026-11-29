using Core.Application.Common.Cqrs;
using Core.Application.Common.Policy;

namespace Core.Application.Features.Auth.Commands.VerifyEmail;

[RequiresCapability(Capability.EmailVerification)]
public sealed record VerifyEmailCommand(string? Token) : ICommand;
