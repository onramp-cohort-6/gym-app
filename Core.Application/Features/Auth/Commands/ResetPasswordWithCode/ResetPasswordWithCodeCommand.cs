using Core.Application.Common.Cqrs;
using Core.Application.Common.Policy;

namespace Core.Application.Features.Auth.Commands.ResetPasswordWithCode;

/// <summary>
/// Public (S10): chooses a new password with the 6-digit code emailed by forgot-password.
/// Every failure (unknown account, wrong, expired or burned code) answers the same 401
/// <c>Auth.InvalidResetCode</c>. Success revokes every session, never skips MFA at the next
/// sign-in, and proves the mailbox, so the email counts as verified.
/// </summary>
[RequiresCapability(Capability.PasswordResetEmail)]
public sealed record ResetPasswordWithCodeCommand(string? Identifier, string? Code, string? NewPassword) : ICommand;
