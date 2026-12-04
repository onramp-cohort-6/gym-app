using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Auth.Commands.CancelMfaReset;

/// <summary>
/// Public: the owner cancels a pending self-service MFA reset with the token from the email, any time before it takes effect.
/// Deliberately not capability-gated (like revoking an invite): a pending reset can always be stopped, even if email was switched
/// off in the meantime. Cancelling twice is a success; a reset that already ran is 409 <c>MfaReset.AlreadyCompleted</c>; an
/// unknown token is 401 <c>MfaReset.InvalidToken</c> (the same answer for every bad token).
/// </summary>
public sealed record CancelMfaResetCommand(string? Token) : ICommand;
