using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Auth.Commands.RunMfaResetCompletion;

/// <summary>
/// Body of the tracked <c>MfaResetCompletion</c> job (every minute): applies every self-service MFA reset whose delay has passed
/// and that was not cancelled. Applying one clears every MFA method and recovery code of the user, revokes every session,
/// logs <c>MfaResetCompleted</c> and sends the security alert. Idempotent and safe to run on two workers at once: each request is
/// claimed with one conditional UPDATE first, a crashed worker's claim expires and is retried, and a request already resolved is
/// never touched again. Also deletes old finished requests. Returns the number of requests it handled.
/// </summary>
public sealed record RunMfaResetCompletionCommand : ICommand<int>;
