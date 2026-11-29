using Core.Application.Common.Cqrs;
using Core.Application.Common.Policy;

namespace Core.Application.Features.Auth.Commands.ForgotPassword;

/// <summary>
/// Public (S10): asks for a password-reset code to be emailed. <c>Identifier</c> is an email or a
/// username. Always answers success, whether or not the account exists, so the endpoint cannot be
/// used to find out who has an account; refused (403 <c>Feature.Disabled</c>) only while email
/// is not active, which is the same for everybody.
/// </summary>
[RequiresCapability(Capability.PasswordResetEmail)]
public sealed record ForgotPasswordCommand(string? Identifier) : ICommand;
